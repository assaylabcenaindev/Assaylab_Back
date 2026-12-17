"""Ejecuta pruebas con perfiles desechables, sin leer ni cambiar secretos reales."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import tempfile
import xml.etree.ElementTree as ET


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--filter", default=None)
    parser.add_argument("--perfil", choices=["limpio", "contaminado", "ambos"], default="ambos")
    parser.add_argument("--results-directory", default="TestResults/aislamiento")
    args = parser.parse_args()
    raiz = Path(__file__).resolve().parents[1]
    identificador = ET.parse(raiz / "src/AssayLab.Api/AssayLab.Api.csproj").findtext(".//UserSecretsId")
    if not identificador or Path(identificador).name != identificador:
        parser.error("UserSecretsId ausente o invalido")
    perfiles = ["limpio", "contaminado"] if args.perfil == "ambos" else [args.perfil]
    for perfil in perfiles:
        with tempfile.TemporaryDirectory(prefix="assaylab-perfil-http-") as temporal:
            entorno = os.environ.copy()
            entorno["APPDATA"] = temporal
            entorno["ASSAYLAB_PERFIL_CONTAMINADO"] = "1" if perfil == "contaminado" else "0"
            if perfil == "contaminado":
                destino = Path(temporal) / "Microsoft/UserSecrets" / identificador / "secrets.json"
                destino.parent.mkdir(parents=True)
                destino.write_text(json.dumps({
                    "Pruebas:SecretoExterno": "perfil-sintetico",
                    "Identidad:ProteccionDatos:CertificadoRuta": str(Path(temporal) / "inexistente.pfx"),
                    "Cors:AllowedOrigins:2": "https://origen-ajeno.invalid",
                    "Correo:Proveedor": "ProveedorInexistente",
                    "Correo:Worker:Habilitado": "true",
                    "Plantillas:SemillaInstitucional:Habilitada": "true",
                }), encoding="utf-8")
            comando = [args.dotnet, "test", "AssayLab.sln", "-c", "Release", "--no-build", "--no-restore",
                       "--logger", "trx;LogFilePrefix=pruebas", "--results-directory",
                       str((raiz / args.results_directory / perfil).resolve())]
            if args.filter:
                comando.extend(["--filter", args.filter])
            print(f"Pruebas con perfil {perfil} desechable", flush=True)
            resultado = subprocess.run(comando, cwd=raiz, env=entorno, check=False)
            if resultado.returncode:
                return resultado.returncode
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
