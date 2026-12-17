"""El receptor administrativo rechaza entornos, referencias y ordenes arbitrarias."""
from pathlib import Path
import shutil
import os
import subprocess
import unittest


BASH = shutil.which("bash")
if os.name == "nt" and shutil.which("git"):
    BASH = str(Path(shutil.which("git")).parents[1] / "bin/bash.exe")


@unittest.skipUnless(BASH, "Requiere Bash")
class RollbackArgumentsTests(unittest.TestCase):
    def ejecutar(self, *argumentos):
        script = Path(__file__).resolve().parents[1] / "rollback.sh"
        return subprocess.run([BASH, script.as_posix(), *argumentos], capture_output=True, check=False)

    def test_sha_completos_y_entorno_explicito(self):
        resultado = self.ejecutar("staging", "a" * 40, "b" * 40, "c" * 64, "--validate-only")
        self.assertEqual(0, resultado.returncode, resultado.stderr)

    def test_rechaza_entorno_travesia_tag_y_comando(self):
        for argumentos in [
            ["../production", "a" * 40, "b" * 40, "c" * 64],
            ["staging", "main", "b" * 40, "c" * 64],
            ["staging", "a" * 40, "b" * 40, "c" * 63],
            ["staging", "a" * 40, "b" * 40, "c" * 64, ";id"],
        ]:
            with self.subTest(argumentos=argumentos):
                self.assertEqual(64, self.ejecutar(*argumentos).returncode)


if __name__ == "__main__":
    unittest.main()
