#!/usr/bin/env python3
"""Reglas Git del proyecto; mensajes de error sin volcar contenido sensible."""
import argparse
import re
import subprocess
import sys
import unicodedata
from pathlib import Path

ASUNTO = re.compile(r"^(feat|fix|docs|test|refactor|perf|ci|build|chore|style|revert)\([A-Za-z0-9_.-]+\)!?: \S.*$")
JIRA = re.compile(r"^Jira: GS-[1-9][0-9]*$", re.MULTILINE)
ATRIBUCION = re.compile(r"(?<![a-z0-9])(claude|codex|chatgpt|gpt(?:[- .]?\d[a-z0-9.-]*)?|anthropic|openai|copilot|gemini|deepseek)(?![a-z0-9])|generated\s+(?:with|by)|co-authored-by:.*(?<![a-z0-9])bot(?![a-z0-9])")


def normalizar_deteccion(texto):
    texto = unicodedata.normalize("NFKC", texto).casefold()
    return "".join(c for c in texto if unicodedata.category(c) != "Cf")


def validar(mensaje, identidades=()):
    errores = []
    mensaje_normalizado = mensaje.replace("\r\n", "\n").replace("\r", "\n")
    lineas = mensaje_normalizado.strip().splitlines()
    if not lineas or not ASUNTO.fullmatch(lineas[0]):
        errores.append("Asunto requerido: tipo(alcance): descripción en español.")
    if not JIRA.search(mensaje_normalizado):
        errores.append("Falta trailer Jira: GS-nn.")
    if ATRIBUCION.search(normalizar_deteccion(mensaje_normalizado)) or any(ATRIBUCION.search(normalizar_deteccion(i)) for i in identidades):
        errores.append("No se permiten atribuciones ni menciones de proveedores/modelos de IA en Git.")
    return errores


def git(*args):
    return subprocess.check_output(["git", *args], text=True, encoding="utf-8").strip()


def listar_commits(rango, historia_previa=None):
    # La historia anterior al encargo se conserva sin reescribirla.
    # Las ramas laterales y todos los commits posteriores siguen siendo obligatorios.
    argumentos = ["rev-list", rango]
    if historia_previa:
        if not re.fullmatch(r"[a-f0-9]{40}", historia_previa):
            raise ValueError("La referencia historica debe ser un SHA completo.")
        extremo = rango.rsplit("..", 1)[-1]
        git("merge-base", "--is-ancestor", historia_previa, extremo)
        argumentos.append("^" + historia_previa)
    return git(*argumentos).splitlines()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    fuente = parser.add_mutually_exclusive_group(required=True)
    fuente.add_argument("--archivo", type=Path)
    fuente.add_argument("--rango", help="Rango Git; valida todos los commits introducidos, incluidas ramas fusionadas")
    parser.add_argument("--identidad", action="store_true")
    parser.add_argument("--historia-previa", type=Path, help="SHA historico fijo anterior a la puesta en marcha del CI/CD")
    args = parser.parse_args()
    if args.historia_previa and not args.rango:
        parser.error("--historia-previa solo se admite con --rango")
    historia_previa = args.historia_previa.read_text(encoding="utf-8").strip() if args.historia_previa else None
    if args.archivo:
        identidades = [git("var", n) for n in ("GIT_AUTHOR_IDENT", "GIT_COMMITTER_IDENT")] if args.identidad else []
        errores = validar(args.archivo.read_text(encoding="utf-8"), identidades)
    else:
        errores = []
        for sha in listar_commits(args.rango, historia_previa):
            mensaje = git("show", "-s", "--format=%B", sha)
            ids = git("show", "-s", "--format=%an <%ae>%n%cn <%ce>", sha).splitlines()
            errores.extend(f"{sha[:12]}: {e}" for e in validar(mensaje, ids))
    for error in errores:
        print(error, file=sys.stderr)
    return bool(errores)


if __name__ == "__main__":
    sys.exit(main())
