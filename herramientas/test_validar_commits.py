import unittest
from unittest.mock import patch
from validar_commits import listar_commits, validar


class ValidacionCommits(unittest.TestCase):
    def test_valido(self):
        self.assertEqual([], validar("feat(T-011): registrar solicitudes\n\nMotivo y pruebas.\n\nJira: GS-6", ["Persona <persona@example.invalid>"]))

    def test_tipo_y_jira(self):
        self.assertEqual(2, len(validar("reserva: cambio")))

    def test_ruptura(self):
        self.assertEqual([], validar("feat(T-011)!: cambiar contrato\n\nJira: GS-6"))

    def test_atribucion_en_cuerpo_o_identidad(self):
        for proveedor in ("Claude", "Codex", "GPT-5", "ChatGPT", "OpenAI", "Copilot", "Gemini", "Ｃｏｄｅｘ", "C\u200bodex"):
            base = "docs(T-006): actualizar reglas\n\nJira: GS-72"
            self.assertTrue(validar(base + "\n" + proveedor))
            self.assertTrue(validar(base, [proveedor + " <bot@example.invalid>"]))
        self.assertTrue(validar(base, ["codex_bot <bot@example.invalid>"]))

    def test_crlf_y_descripcion_corta(self):
        self.assertEqual([], validar("fix(T-006): x\r\n\r\nJira: GS-72\r\n"))

    def test_no_modifica_mensaje(self):
        mensaje = "feat(T-001): ejemplo\n\nCo-Authored-By: Claude\nJira: GS-52"
        original = mensaje
        validar(mensaje)
        self.assertEqual(original, mensaje)

    def test_solo_proyecto_gs(self):
        self.assertTrue(validar("fix(T-006): corregir regla\n\nJira: OTRO-1"))

    @patch("validar_commits.git", return_value="merge\nrama")
    def test_rango_incluye_commits_de_ramas_laterales(self, ejecutar_git):
        self.assertEqual(["merge", "rama"], listar_commits("base..head"))
        ejecutar_git.assert_called_once_with("rev-list", "base..head")


class HistoriaPreviaFija(unittest.TestCase):
    @patch("validar_commits.git", side_effect=["", "nuevo\nlateral"])
    def test_excluye_solo_ancestros_del_hito(self, ejecutar_git):
        hito = "a" * 40
        self.assertEqual(["nuevo", "lateral"], listar_commits("base..head", hito))
        self.assertEqual(("merge-base", "--is-ancestor", hito, "head"), ejecutar_git.call_args_list[0].args)
        self.assertEqual(("rev-list", "base..head", "^" + hito), ejecutar_git.call_args_list[1].args)

    def test_rechaza_referencias_y_opciones_como_hito(self):
        for hito in ("HEAD", "--all", "a" * 39, "A" * 40):
            with self.subTest(hito=hito):
                with self.assertRaises(ValueError):
                    listar_commits("base..head", hito)


if __name__ == "__main__":
    unittest.main()
