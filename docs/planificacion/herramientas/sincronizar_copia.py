#!/usr/bin/env python3
"""Sincroniza docs/planificacion/ del backend (autoritativo) hacia el frontend (copia).

Copia el contenido tal como está en un COMMIT del backend (no el árbol de trabajo),
escribe MANIFIESTO_SINCRONIZACION.json con hashes SHA-256 y permite verificar la copia.

Uso:
  python sincronizar_copia.py copiar    --back RUTA_BACK --front RUTA_FRONT [--commit SHA] --equipo EQUIPO-0X --sesion ID
  python sincronizar_copia.py verificar --back RUTA_BACK --front RUTA_FRONT

No hace commits ni push: eso lo hace el agente siguiendo PROTOCOLO_MULTIAGENTE.md §9.
Solo usa la biblioteca estándar.
"""
import argparse
import datetime
import hashlib
import json
import os
import subprocess
import sys

RUTA_DOCS = "docs/planificacion"
MANIFIESTO = "MANIFIESTO_SINCRONIZACION.json"
VERSION_ESQUEMA = "1.0.0"
REMOTO_BACK = "https://github.com/assaylabcenaindev/Assaylab_Back"
RAMA_BACK = "developer"
# Archivos que no se copian: el manifiesto se genera en destino.
EXCLUIDOS = {MANIFIESTO}


def git(repo, *args, binario=False):
    salida = subprocess.run(["git", "-C", repo, *args], capture_output=True, check=True)
    return salida.stdout if binario else salida.stdout.decode("utf-8").strip()


def archivos_en_commit(back, commit):
    lista = git(back, "ls-tree", "-r", "--name-only", commit, "--", RUTA_DOCS).splitlines()
    return [r for r in lista if os.path.basename(r) not in EXCLUIDOS]


def ultimo_commit_relevante(back, ref):
    # Commits que solo tocan RESERVAS.json no obligan a resincronizar.
    return git(back, "log", "-1", "--format=%H", ref, "--", RUTA_DOCS,
               f":(exclude){RUTA_DOCS}/RESERVAS.json")


def sha256(contenido):
    # Hash sobre fines de línea LF: evita falsas alarmas cuando Git convierte a CRLF en Windows (core.autocrlf).
    return hashlib.sha256(contenido.replace(b"\r\n", b"\n")).hexdigest()


def copiar(a):
    git(a.back, "fetch", "origin")
    commit = a.commit or git(a.back, "rev-parse", f"origin/{RAMA_BACK}")
    commit = git(a.back, "rev-parse", commit)
    # El commit debe estar publicado en el remoto; una copia de algo no publicado no sirve a la otra computadora.
    contenido_remoto = git(a.back, "branch", "-r", "--contains", commit)
    if f"origin/{RAMA_BACK}" not in contenido_remoto:
        sys.exit(f"ERROR: {commit} no está en origin/{RAMA_BACK}. Publica primero el backend.")
    destino = os.path.join(a.front, RUTA_DOCS)
    verificar_sin_ediciones_locales(a.front)
    entradas = []
    for ruta in archivos_en_commit(a.back, commit):
        datos = git(a.back, "show", f"{commit}:{ruta}", binario=True)
        relativa = os.path.relpath(ruta, RUTA_DOCS).replace(os.sep, "/")
        salida = os.path.join(destino, relativa)
        os.makedirs(os.path.dirname(salida), exist_ok=True)
        with open(salida, "wb") as f:
            f.write(datos)
        entradas.append({"ruta": relativa, "sha256": sha256(datos)})
    # Eliminar de la copia lo que ya no existe en el origen (solo dentro de docs/planificacion).
    esperados = {e["ruta"] for e in entradas} | {MANIFIESTO}
    for raiz, _, nombres in os.walk(destino):
        for n in nombres:
            rel = os.path.relpath(os.path.join(raiz, n), destino).replace(os.sep, "/")
            if rel not in esperados:
                os.remove(os.path.join(raiz, n))
                print(f"eliminado de la copia: {rel}")
    manifiesto = {
        "version_esquema_documentacion": VERSION_ESQUEMA,
        "origen": {"repositorio": REMOTO_BACK, "rama": RAMA_BACK, "ruta": RUTA_DOCS + "/", "commit": commit},
        "sincronizado_utc": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "sincronizado_por": {"equipo": a.equipo, "sesion": a.sesion},
        "archivos": sorted(entradas, key=lambda e: e["ruta"]),
        "hash_excluye": [MANIFIESTO],
        "hash_normalizacion": "SHA-256 del contenido con fines de linea convertidos a LF",
        "nota": "Copia de solo lectura. Editar en el origen y volver a sincronizar. RESERVAS.json aquí es informativo; la autoridad es origin/developer del backend.",
    }
    with open(os.path.join(destino, MANIFIESTO), "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifiesto, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"Copiados {len(entradas)} archivos desde {commit[:12]}. Revisa 'git status' en el frontend y publica según el protocolo.")


def leer_manifiesto(front):
    ruta = os.path.join(front, RUTA_DOCS, MANIFIESTO)
    if not os.path.exists(ruta):
        return None
    with open(ruta, encoding="utf-8") as f:
        return json.load(f)


def verificar_sin_ediciones_locales(front):
    m = leer_manifiesto(front)
    if not m:
        return
    destino = os.path.join(front, RUTA_DOCS)
    alterados = []
    for e in m["archivos"]:
        p = os.path.join(destino, e["ruta"])
        if not os.path.exists(p) or sha256(open(p, "rb").read()) != e["sha256"]:
            alterados.append(e["ruta"])
    if alterados:
        sys.exit("ERROR: la copia del frontend fue editada o está incompleta: " + ", ".join(alterados)
                 + ". No sobrescribir: revisar el cambio, llevarlo al origen si procede y registrar la discrepancia.")


def verificar(a):
    git(a.back, "fetch", "origin")
    m = leer_manifiesto(a.front)
    if not m:
        sys.exit("SIN_COPIA: el frontend no tiene manifiesto. Ejecutar 'copiar'.")
    verificar_sin_ediciones_locales(a.front)
    esperado = ultimo_commit_relevante(a.back, f"origin/{RAMA_BACK}")
    origen = m["origen"]["commit"]
    es_ancestro = subprocess.run(["git", "-C", a.back, "merge-base", "--is-ancestor", esperado, origen]).returncode == 0
    if es_ancestro:
        print(f"AL_DIA: copia en {origen[:12]} (último cambio relevante {esperado[:12]}).")
    else:
        sys.exit(f"DESACTUALIZADA: copia en {origen[:12]}, origen tiene cambios relevantes hasta {esperado[:12]}. Ejecutar 'copiar'.")


def main():
    p = argparse.ArgumentParser()
    p.add_argument("accion", choices=["copiar", "verificar"])
    p.add_argument("--back", required=True)
    p.add_argument("--front", required=True)
    p.add_argument("--commit")
    p.add_argument("--equipo", default="SIN_IDENTIFICAR")
    p.add_argument("--sesion", default="SIN_SESION")
    a = p.parse_args()
    copiar(a) if a.accion == "copiar" else verificar(a)


if __name__ == "__main__":
    main()
