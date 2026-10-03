"""Pruebas sin red, credenciales ni escrituras Jira reales."""

import copy
import io
import unittest
import urllib.error
from unittest.mock import patch

import sincronizar_jira as jira


def entrega(estado="EN_QA"):
    return {"version": 1, "tarea": "T-006", "jira": "GS-72", "estado": estado,
            "sha": "a" * 40, "resumen": "Herramientas verificadas con HTTP simulado.", "evidencia": {}}


def cierre():
    datos = entrega("COMPLETADA")
    datos["evidencia"] = {
        "implementador": "sesion-implementacion", "revisor": "sesion-revision",
        "revision_aprobada": True, "revision_referencia": "docs/evidencias/T-006/revision.md",
        "pruebas_aprobadas": True, "pruebas": [{"comando": "python -m unittest", "reporte": "docs/evidencias/T-006/pruebas.md",
                                               "repo": "BE", "sha": "a" * 40, "resultado": "APROBADA"}],
        "integracion": {"BE": "a" * 40}, "repos_afectados": ["BE"], "rama_integracion": "developer",
        "criterios_cumplidos": True, "bloqueos_externos": [],
    }
    return datos


class FakeJira:
    def __init__(self):
        self.issue = {"key": "GS-72", "fields": {"project": {"key": "GS"},
                      "status": {"name": "To Do", "statusCategory": {"key": "new"}},
                      "labels": ["plan-T-006", "etiqueta-ajena"], "description": "NO CAMBIAR",
                      "duedate": "2026-10-09", "timeoriginalestimate": 16000}}
        self.comments = []
        self.calls = []
        self.timeout = None
        self.perder = False
        self.rechazar = False
        self.transiciones = [
            {"id": "variable-73", "name": "In Progress",
             "to": {"name": "In Progress", "statusCategory": {"key": "indeterminate"}}},
            {"id": "variable-95", "name": "Done",
             "to": {"name": "Done", "statusCategory": {"key": "done"}}},
        ]

    def request(self, metodo, ruta, cuerpo=None):
        self.calls.append((metodo, ruta, copy.deepcopy(cuerpo)))
        if metodo == "GET":
            if "/comment?" in ruta:
                from urllib.parse import parse_qs, urlsplit
                inicio = int(parse_qs(urlsplit(ruta).query)["startAt"][0])
                return {"total": len(self.comments), "comments": copy.deepcopy(self.comments[inicio:inicio+100])}
            if ruta.endswith("/transitions"):
                return {"transitions": self.transiciones}
            return copy.deepcopy(self.issue)
        if self.rechazar:
            raise jira.ErrorSeguro("HTTP rechazado.")
        falla = self.timeout == metodo
        if not (falla and self.perder):
            if ruta.endswith("/transitions"):
                destino = next(t["to"] for t in self.transiciones if t["id"] == cuerpo["transition"]["id"])
                self.issue["fields"]["status"] = copy.deepcopy(destino)
            elif ruta.endswith("/comment"):
                self.comments.append({"body": copy.deepcopy(cuerpo["body"])})
            else:
                for op in cuerpo["update"]["labels"]:
                    if "remove" in op:
                        self.issue["fields"]["labels"].remove(op["remove"])
                    elif op["add"] not in self.issue["fields"]["labels"]:
                        self.issue["fields"]["labels"].append(op["add"])
        if falla:
            raise jira.ResultadoIncierto("Timeout simulado.")
        return {}


class PruebasSincronizacion(unittest.TestCase):
    def test_simulacion_solo_get(self):
        fake = FakeJira()
        antes = copy.deepcopy(fake.issue)
        salida = jira.Sincronizador(fake, entrega()).ejecutar()
        self.assertEqual(salida["modo"], "simulacion")
        self.assertEqual(salida["operaciones"], ["estado", "etiquetas", "comentario"])
        self.assertTrue(all(m == "GET" for m, _, _ in fake.calls))
        self.assertEqual(fake.issue, antes)

    def test_apply_preserva_campos_y_es_idempotente(self):
        fake = FakeJira()
        fake.issue["fields"]["labels"] += ["lista", "etiqueta-otra"]
        antes = copy.deepcopy(fake.issue["fields"])
        sync = jira.Sincronizador(fake, entrega())
        sync.ejecutar(True)
        self.assertEqual(fake.issue["fields"]["status"]["name"], "In Progress")
        self.assertIn("en-qa", fake.issue["fields"]["labels"])
        self.assertNotIn("lista", fake.issue["fields"]["labels"])
        for campo in ("description", "duedate", "timeoriginalestimate"):
            self.assertEqual(fake.issue["fields"][campo], antes[campo])
        self.assertIn("etiqueta-ajena", fake.issue["fields"]["labels"])
        self.assertIn("etiqueta-otra", fake.issue["fields"]["labels"])
        for metodo, _, body in fake.calls:
            if metodo == "PUT":
                self.assertEqual(set(body), {"update"})
                self.assertEqual(set(body["update"]), {"labels"})
        fake.calls.clear()
        self.assertEqual(sync.ejecutar(True)["operaciones"], [])
        self.assertEqual(len(fake.comments), 1)
        self.assertTrue(all(m == "GET" for m, _, _ in fake.calls))

    def test_proyecto_ajeno_y_campos_libres(self):
        for cambiar in ({"jira": "OTRO-72"}, {"jira": "GS-72/../GS-1"}, {"description": "alterar"}, {"sha": "abcdef"}):
            datos = entrega()
            datos.update(cambiar)
            with self.subTest(cambiar=cambiar), self.assertRaises(jira.ErrorSeguro):
                jira.validar_entrega(datos)

    def test_vinculo_remoto_obligatorio(self):
        for cambio in ("proyecto", "etiqueta", "clave"):
            fake = FakeJira()
            if cambio == "proyecto":
                fake.issue["fields"]["project"]["key"] = "OTRO"
            elif cambio == "etiqueta":
                fake.issue["fields"]["labels"] = ["plan-T-005"]
            else:
                fake.issue["key"] = "GS-73"
            with self.subTest(cambio=cambio), self.assertRaises(jira.ErrorSeguro):
                jira.Sincronizador(fake, entrega()).ejecutar(True)
            self.assertTrue(all(m == "GET" for m, _, _ in fake.calls))

    def test_bloqueada_conserva_estado(self):
        fake = FakeJira()
        jira.Sincronizador(fake, entrega("BLOQUEADA")).ejecutar(True)
        self.assertEqual(fake.issue["fields"]["status"]["name"], "To Do")
        self.assertIn("bloqueada", fake.issue["fields"]["labels"])

    def test_comentarios_paginados_sin_duplicacion(self):
        fake = FakeJira()
        fake.comments = [{"body": {"type": "doc", "content": []}} for _ in range(101)]
        _, body = jira.comentario(entrega())
        fake.comments.append({"body": body})
        jira.Sincronizador(fake, entrega()).ejecutar(True)
        self.assertEqual(len(fake.comments), 102)

    def test_marcador_conflictivo_no_sobrescribe(self):
        fake = FakeJira()
        datos = entrega()
        _, body = jira.comentario(datos)
        fake.comments.append({"body": body})
        datos["resumen"] = "Resumen diferente"
        with self.assertRaises(jira.ErrorSeguro):
            jira.Sincronizador(fake, datos).ejecutar(True)
        self.assertTrue(all(m == "GET" for m, _, _ in fake.calls))

    def test_timeout_confirmado_no_repite_escritura(self):
        fake = FakeJira()
        fake.timeout = "POST"
        jira.Sincronizador(fake, entrega()).ejecutar(True)
        self.assertEqual(len(fake.comments), 1)
        self.assertEqual(sum(m == "POST" for m, _, _ in fake.calls), 2)  # transición y comentario, una vez cada uno

    def test_timeout_no_confirmado_detiene_sin_reintentar(self):
        fake = FakeJira()
        fake.timeout = "POST"
        fake.perder = True
        with self.assertRaises(jira.ResultadoIncierto):
            jira.Sincronizador(fake, entrega()).ejecutar(True)
        self.assertEqual(sum(m != "GET" for m, _, _ in fake.calls), 1)
        self.assertEqual(fake.comments, [])

    def test_fallo_http_detiene(self):
        fake = FakeJira()
        fake.rechazar = True
        with self.assertRaises(jira.ErrorSeguro):
            jira.Sincronizador(fake, entrega()).ejecutar(True)
        self.assertEqual(sum(m != "GET" for m, _, _ in fake.calls), 1)

    def test_transicion_inexistente_o_ambigua_no_escribe(self):
        for opciones in ([], FakeJira().transiciones * 2):
            fake = FakeJira()
            fake.transiciones = opciones
            with self.assertRaises(jira.ErrorSeguro):
                jira.Sincronizador(fake, entrega()).ejecutar(True)
            self.assertTrue(all(m == "GET" for m, _, _ in fake.calls))

    def test_cierre_valido(self):
        fake = FakeJira()
        jira.Sincronizador(fake, cierre()).ejecutar(True)
        self.assertEqual(fake.issue["fields"]["status"]["name"], "Done")

    def test_mapeo_por_categoria_no_depende_del_idioma(self):
        fake = FakeJira()
        fake.issue["fields"]["status"]["name"] = "Tareas por hacer"
        fake.transiciones[0]["to"]["name"] = "En curso"
        jira.Sincronizador(fake, entrega()).ejecutar(True)
        self.assertEqual(fake.issue["fields"]["status"]["name"], "En curso")
        self.assertEqual(fake.issue["fields"]["status"]["statusCategory"]["key"], "indeterminate")

    def test_cierres_invalidos(self):
        cambios = [{"revisor": "sesion-implementacion"}, {"revision_aprobada": False}, {"pruebas_aprobadas": "true"},
                   {"bloqueos_externos": ["D-05"]}, {"rama_integracion": "main"}, {"integracion": {}},
                   {"pruebas": []}, {"repos_afectados": ["BE", "FE"]}, {"revision_referencia": ""}]
        for cambiar in cambios:
            datos = cierre()
            datos["evidencia"].update(cambiar)
            with self.subTest(cambiar=cambiar), self.assertRaises(jira.ErrorSeguro):
                jira.validar_entrega(datos)
        datos = cierre()
        datos["evidencia"]["pruebas"][0]["sha"] = "b" * 40
        with self.assertRaises(jira.ErrorSeguro):
            jira.validar_entrega(datos)

    def test_no_reabre_finalizada(self):
        fake = FakeJira()
        fake.issue["fields"]["status"] = {"name": "Done", "statusCategory": {"key": "done"}}
        with self.assertRaises(jira.ErrorSeguro):
            jira.Sincronizador(fake, entrega()).ejecutar(True)

    def test_allowlist_url_y_credenciales(self):
        for sitio in ("http://udla-team-q2p0la5a.atlassian.net", jira.SITIO + ".evil", jira.SITIO + "/otro", "https://user:pass@udla-team-q2p0la5a.atlassian.net"):
            with self.subTest(sitio=sitio), self.assertRaises(jira.ErrorSeguro):
                jira.ClienteJira({"JIRA_BASE_URL": sitio, "JIRA_EMAIL": "ejemplo", "JIRA_API_TOKEN": "ejemplo"})
        with self.assertRaises(jira.ErrorSeguro):
            jira.ClienteJira({"JIRA_BASE_URL": jira.SITIO})

    def test_credenciales_no_se_publican(self):
        datos = entrega()
        datos["resumen"] = "valor-privado-prueba"
        with patch.dict("os.environ", {"JIRA_API_TOKEN": "valor-privado-prueba"}):
            with self.assertRaises(jira.ErrorSeguro):
                jira.validar_entrega(datos)

    def test_transporte_no_filtra_error_http(self):
        cliente = jira.ClienteJira({"JIRA_BASE_URL": jira.SITIO, "JIRA_EMAIL": "usuario", "JIRA_API_TOKEN": "secreto-prueba"})
        error = urllib.error.HTTPError(jira.SITIO, 400, "secreto-prueba", {}, io.BytesIO(b"secreto-prueba"))
        with patch.object(cliente._opener, "open", side_effect=error):
            with self.assertRaises(jira.ErrorSeguro) as recibido:
                cliente.request("GET", "/rest/api/3/issue/GS-72")
        self.assertNotIn("secreto-prueba", str(recibido.exception))
        self.assertIn("400", str(recibido.exception))

    def test_transporte_timeout_sin_reintento(self):
        cliente = jira.ClienteJira({"JIRA_BASE_URL": jira.SITIO, "JIRA_EMAIL": "usuario", "JIRA_API_TOKEN": "secreto-prueba"})
        with patch.object(cliente._opener, "open", side_effect=TimeoutError("secreto-prueba")) as abrir:
            with self.assertRaises(jira.ResultadoIncierto) as recibido:
                cliente.request("POST", "/rest/api/3/issue/GS-72/comment", {})
        self.assertNotIn("secreto-prueba", str(recibido.exception))
        self.assertEqual(abrir.call_count, 1)

    def test_transporte_redireccion_rechazada(self):
        with self.assertRaises(jira.ErrorSeguro):
            jira.SinRedireccion().redirect_request(None, None, 302, "", {}, "https://destino-ajeno.example")


if __name__ == "__main__":
    unittest.main()
