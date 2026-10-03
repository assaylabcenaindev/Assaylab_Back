#!/usr/bin/env python3
"""Sincronización acotada de entregas con Jira GS; solo lectura salvo --apply."""

import argparse
import base64
import json
import os
import re
import sys
import urllib.error
import urllib.request
from pathlib import Path

SITIO = "https://udla-team-q2p0la5a.atlassian.net"
ESTADOS = {
    "PENDIENTE": ("new", None),
    "LISTA": ("new", "lista"),
    "EN_PROGRESO": ("indeterminate", None),
    "EN_REVISION": ("indeterminate", "en-revision"),
    "EN_QA": ("indeterminate", "en-qa"),
    "BLOQUEADA": (None, "bloqueada"),
    "PENDIENTE_DE_VERIFICACION": (None, "verificar"),
    "COMPLETADA": ("done", None),
}
ETIQUETAS_ESTADO = {v[1] for v in ESTADOS.values() if v[1]}
SHA = re.compile(r"[0-9a-f]{40}")


class ErrorSeguro(Exception):
    """Mensaje deliberadamente libre de cuerpos HTTP y credenciales."""


class ResultadoIncierto(ErrorSeguro):
    pass


def exigir(condicion, mensaje):
    if not condicion:
        raise ErrorSeguro(mensaje)


def texto(valor):
    return isinstance(valor, str) and bool(valor.strip())


def categoria_estado(estado):
    categoria = estado.get("statusCategory", {}).get("key") if isinstance(estado, dict) else None
    exigir(categoria in {"new", "indeterminate", "done"},
           "Jira devolvió una categoría de estado no admitida; no se altera el workflow.")
    return categoria


def validar_entrega(datos):
    campos = {"version", "tarea", "jira", "estado", "sha", "resumen", "evidencia"}
    exigir(isinstance(datos, dict) and set(datos) == campos,
           "La entrega debe contener exactamente los campos del contrato; no se admiten campos Jira libres.")
    exigir(type(datos["version"]) is int and datos["version"] == 1, "Versión de entrega no admitida.")
    exigir(isinstance(datos["tarea"], str) and re.fullmatch(r"T-\d{3}[a-z]?", datos["tarea"]), "Tarea inválida.")
    exigir(isinstance(datos["jira"], str) and re.fullmatch(r"GS-[1-9]\d*", datos["jira"]), "Solo se admite el proyecto GS.")
    exigir(datos["estado"] in ESTADOS, "Estado no admitido.")
    exigir(isinstance(datos["sha"], str) and SHA.fullmatch(datos["sha"]), "Se exige SHA Git completo en minúsculas.")
    exigir(texto(datos["resumen"]) and len(datos["resumen"]) <= 2000, "Resumen requerido, máximo 2000 caracteres.")
    evidencia = datos["evidencia"]
    exigir(isinstance(evidencia, dict), "Evidencia debe ser un objeto.")
    if datos["estado"] == "COMPLETADA":
        requeridos = {"implementador", "revisor", "revision_aprobada", "revision_referencia",
                      "pruebas_aprobadas", "pruebas", "integracion", "repos_afectados",
                      "rama_integracion", "criterios_cumplidos", "bloqueos_externos"}
        exigir(set(evidencia) == requeridos, "Cierre requiere evidencia estructurada completa.")
        exigir(all(texto(evidencia[k]) for k in ("implementador", "revisor", "revision_referencia")),
               "Faltan responsables o referencias de revisión y pruebas.")
        exigir(evidencia["implementador"].strip().casefold() != evidencia["revisor"].strip().casefold(),
               "El revisor debe ser independiente del implementador.")
        exigir(all(evidencia[k] is True for k in ("revision_aprobada", "pruebas_aprobadas", "criterios_cumplidos")),
               "No se puede cerrar con revisión, pruebas o criterios pendientes.")
        exigir(evidencia["bloqueos_externos"] == [], "No se puede cerrar con bloqueos externos.")
        exigir(evidencia["rama_integracion"] == "developer", "Solo se admite integración en developer.")
        repos = evidencia["repos_afectados"]
        integracion = evidencia["integracion"]
        exigir(isinstance(repos, list) and repos and all(r in ("BE", "FE") for r in repos)
               and len(set(repos)) == len(repos), "Repositorios afectados inválidos.")
        exigir(isinstance(integracion, dict) and set(integracion) == set(repos)
               and all(isinstance(s, str) and SHA.fullmatch(s) for s in integracion.values()),
               "Falta SHA de integración de cada repositorio afectado.")
        exigir(datos["sha"] in integracion.values(), "El SHA de entrega debe corresponder a la integración declarada.")
        pruebas = evidencia["pruebas"]
        exigir(isinstance(pruebas, list) and bool(pruebas), "Faltan ejecuciones de pruebas.")
        for prueba in pruebas:
            exigir(isinstance(prueba, dict) and set(prueba) == {"comando", "reporte", "repo", "sha", "resultado"},
                   "Cada prueba necesita comando, reporte, repositorio, SHA y resultado.")
            exigir(texto(prueba["comando"]) and texto(prueba["reporte"]) and prueba["resultado"] == "APROBADA"
                   and prueba["repo"] in integracion and prueba["sha"] == integracion[prueba["repo"]],
                   "Las pruebas deben aprobar el SHA integrado y conservar comando y reporte.")
        exigir({p["repo"] for p in pruebas} == set(repos), "Faltan pruebas del SHA integrado de algún repositorio.")
    # El JSON se publicará como evidencia: impedir filtración accidental de credenciales del proceso.
    serializado = json.dumps(datos, ensure_ascii=False)
    for clave in ("JIRA_API_TOKEN", "JIRA_EMAIL"):
        secreto = os.environ.get(clave)
        exigir(not secreto or secreto not in serializado, "La entrega contiene una credencial del entorno.")
    exigir(len(serializado) <= 15000, "Entrega demasiado grande.")
    return datos


class SinRedireccion(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        raise ErrorSeguro("Redirección HTTP rechazada para proteger credenciales.")


class ClienteJira:
    def __init__(self, entorno=None):
        entorno = os.environ if entorno is None else entorno
        exigir(entorno.get("JIRA_BASE_URL", "").rstrip("/") == SITIO, "Sitio Jira no permitido.")
        exigir(entorno.get("JIRA_PROJECT_KEY", "GS") == "GS", "Proyecto Jira no permitido.")
        exigir(bool(entorno.get("JIRA_EMAIL")) and bool(entorno.get("JIRA_API_TOKEN")), "Faltan credenciales Jira en el entorno.")
        credencial = (entorno["JIRA_EMAIL"] + ":" + entorno["JIRA_API_TOKEN"]).encode("utf-8")
        self._autorizacion = "Basic " + base64.b64encode(credencial).decode("ascii")
        self._opener = urllib.request.build_opener(SinRedireccion())

    def request(self, metodo, ruta, cuerpo=None):
        exigir(metodo in ("GET", "PUT", "POST") and ruta.startswith("/rest/api/3/issue/GS-"), "Operación fuera del alcance.")
        req = urllib.request.Request(SITIO + ruta,
                                     data=None if cuerpo is None else json.dumps(cuerpo).encode("utf-8"),
                                     headers={"Authorization": self._autorizacion,
                                              "Accept": "application/json", "Content-Type": "application/json"},
                                     method=metodo)
        try:
            with self._opener.open(req, timeout=30) as respuesta:
                contenido = respuesta.read()
                return json.loads(contenido) if contenido else {}
        except urllib.error.HTTPError as error:
            if error.code >= 500 or error.code in (408, 429):
                raise ResultadoIncierto("Respuesta HTTP incierta; verificar antes de reintentar.") from None
            raise ErrorSeguro("Jira rechazó la operación (HTTP %d); no se imprimió el cuerpo." % error.code) from None
        except (urllib.error.URLError, TimeoutError, OSError, ValueError):
            raise ResultadoIncierto("No se confirmó la respuesta Jira; no se reintentó la escritura.") from None


def texto_adf(nodo):
    if isinstance(nodo, dict):
        return ([nodo["text"]] if nodo.get("type") == "text" else []) + [t for n in nodo.get("content", []) for t in texto_adf(n)]
    return []


def comentario(datos):
    marcador = "[assaylab-entrega:%s:%s:%s]" % (datos["tarea"], datos["sha"], datos["estado"])
    lineas = [marcador, "Entrega %s · %s · %s" % (datos["tarea"], datos["jira"], datos["estado"]),
              datos["resumen"], "Evidencia declarada: " + json.dumps(datos["evidencia"], ensure_ascii=False, sort_keys=True)]
    return marcador, {"type": "doc", "version": 1,
                      "content": [{"type": "paragraph", "content": [{"type": "text", "text": linea}]} for linea in lineas]}


class Sincronizador:
    def __init__(self, cliente, datos):
        self.cliente = cliente
        self.datos = validar_entrega(datos)
        self.ruta = "/rest/api/3/issue/" + datos["jira"]

    def incidencia(self):
        issue = self.cliente.request("GET", self.ruta + "?fields=project,status,labels")
        exigir(issue.get("key") == self.datos["jira"] and issue.get("fields", {}).get("project", {}).get("key") == "GS",
               "La incidencia recibida no corresponde al proyecto y clave solicitados.")
        etiquetas = issue["fields"]["labels"]
        exigir("plan-" + self.datos["tarea"] in etiquetas, "La incidencia no está vinculada a la tarea mediante su etiqueta plan-T-NNN.")
        return issue["fields"]

    def tiene_comentario(self, marcador, cuerpo):
        inicio = 0
        while True:
            pagina = self.cliente.request("GET", self.ruta + "/comment?startAt=%d&maxResults=100" % inicio)
            comentarios = pagina["comments"]
            for item in comentarios:
                if marcador in texto_adf(item["body"]):
                    exigir(texto_adf(item["body"]) == texto_adf(cuerpo), "Marcador existente con evidencia distinta; requiere conciliación manual.")
                    return True
            inicio += len(comentarios)
            if inicio >= pagina["total"]:
                return False
            exigir(bool(comentarios), "Paginación incompleta de comentarios; escritura detenida.")

    def escribir_verificado(self, metodo, ruta, cuerpo, comprobar):
        try:
            self.cliente.request(metodo, ruta, cuerpo)
        except ResultadoIncierto:
            if comprobar():
                return
            raise ResultadoIncierto("Escritura incierta y no observada. No se reintentó; conciliar Jira antes de otra ejecución.") from None
        exigir(comprobar(), "La escritura no se refleja en Jira; detener y conciliar antes de continuar.")

    def ejecutar(self, aplicar=False):
        actual = self.incidencia()
        categoria_destino, etiqueta = ESTADOS[self.datos["estado"]]
        categoria_actual = categoria_estado(actual["status"])
        # Un evento antiguo no debe reabrir una tarea cerrada.
        exigir(categoria_actual != "done" or categoria_destino in (None, "done"),
               "No se reabren tareas finalizadas automáticamente.")
        marcador, cuerpo = comentario(self.datos)
        existe = self.tiene_comentario(marcador, cuerpo)
        cambios = []
        if categoria_destino and categoria_actual != categoria_destino:
            opciones = self.cliente.request("GET", self.ruta + "/transitions")["transitions"]
            candidatas = [t for t in opciones if t.get("to", {}).get("statusCategory", {}).get("key") == categoria_destino]
            exigir(len(candidatas) == 1, "No existe una transición única al estado solicitado; no se altera el workflow.")
            cambios.append("estado")
            if aplicar:
                # Volver a leer antes de escribir; no sobrescribir un cambio concurrente.
                exigir(self.incidencia()["status"]["name"] == actual["status"]["name"], "El estado cambió durante la operación; repetir la lectura.")
                self.escribir_verificado("POST", self.ruta + "/transitions", {"transition": {"id": candidatas[0]["id"]}},
                                         lambda: categoria_estado(self.incidencia()["status"]) == categoria_destino)
        presentes = set(actual["labels"]) & ETIQUETAS_ESTADO
        deseadas = {etiqueta} if etiqueta else set()
        if presentes != deseadas:
            cambios.append("etiquetas")
            if aplicar:
                presentes = set(self.incidencia()["labels"]) & ETIQUETAS_ESTADO
                operaciones = [{"remove": v} for v in sorted(presentes - deseadas)] + [{"add": v} for v in sorted(deseadas - presentes)]
                if operaciones:
                    self.escribir_verificado("PUT", self.ruta, {"update": {"labels": operaciones}},
                                             lambda: set(self.incidencia()["labels"]) & ETIQUETAS_ESTADO == deseadas)
        if not existe:
            cambios.append("comentario")
            if aplicar and not self.tiene_comentario(marcador, cuerpo):
                self.escribir_verificado("POST", self.ruta + "/comment", {"body": cuerpo},
                                         lambda: self.tiene_comentario(marcador, cuerpo))
        if aplicar:
            final = self.incidencia()
            exigir(not categoria_destino or categoria_estado(final["status"]) == categoria_destino,
                   "Estado final inesperado; conciliar.")
            exigir(set(final["labels"]) & ETIQUETAS_ESTADO == deseadas, "Etiquetas finales inesperadas; conciliar.")
            exigir(self.tiene_comentario(marcador, cuerpo), "Comentario final no verificado.")
        return {"modo": "aplicado" if aplicar else "simulacion", "jira": self.datos["jira"],
                "tarea": self.datos["tarea"], "estado": self.datos["estado"], "operaciones": cambios}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("entrega", type=Path, help="JSON de entrega sin secretos")
    parser.add_argument("--apply", action="store_true", help="Aplicar operaciones verificadas; sin esta opción solo GET")
    args = parser.parse_args(argv)
    try:
        datos = validar_entrega(json.loads(args.entrega.read_text(encoding="utf-8-sig")))
        salida = Sincronizador(ClienteJira(), datos).ejecutar(args.apply)
        print(json.dumps(salida, ensure_ascii=False))
        return 0
    except (ErrorSeguro, OSError, ValueError, KeyError, TypeError) as error:
        mensaje = str(error) if isinstance(error, ErrorSeguro) else "Entrada o respuesta inválida; no se muestra contenido sensible."
        print("ERROR: " + mensaje, file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
