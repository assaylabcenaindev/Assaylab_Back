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


def listar_commits(rango):
    # Incluye los commits introducidos por ramas laterales; first-parent ocultaría
    # exactamente los mensajes que una integración con merge debe inspeccionar.
    return git("rev-list", rango).splitlines()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    fuente = parser.add_mutually_exclusive_group(required=True)
    fuente.add_argument("--archivo", type=Path)
    fuente.add_argument("--rango", help="Rango Git; valida todos los commits introducidos, incluidas ramas fusionadas")
    parser.add_argument("--identidad", action="store_true")
    args = parser.parse_args()
    if args.archivo:
        identidades = [git("var", n) for n in ("GIT_AUTHOR_IDENT", "GIT_COMMITTER_IDENT")] if args.identidad else []
        errores = validar(args.archivo.read_text(encoding="utf-8"), identidades)
    else:
        errores = []
        for sha in listar_commits(args.rango):
            mensaje = git("show", "-s", "--format=%B", sha)
            ids = git("show", "-s", "--format=%an <%ae>%n%cn <%ce>", sha).splitlines()
            errores.extend(f"{sha[:12]}: {e}" for e in validar(mensaje, ids))
    for error in errores:
        print(error, file=sys.stderr)
    return bool(errores)


if __name__ == "__main__":
    sys.exit(main())
