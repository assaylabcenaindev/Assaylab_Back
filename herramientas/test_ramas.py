import os
from pathlib import Path
import shutil
import subprocess
import unittest

BASH = shutil.which('bash')
if os.name == 'nt' and shutil.which('git'):
    BASH = str(Path(shutil.which('git')).parents[1] / 'bin/bash.exe')


@unittest.skipUnless(BASH, 'Requiere Bash')
class PoliticaRamasTests(unittest.TestCase):
    def publicar(self, destino, local_sha='a' * 40):
        hook = Path(__file__).resolve().parents[1] / '.githooks/pre-push'
        entrada = f'refs/heads/local {local_sha} {destino} {"b" * 40}\n'
        return subprocess.run([BASH, hook.as_posix()], input=entrada, text=True, capture_output=True, check=False).returncode

    def test_publica_solo_ramas_autorizadas(self):
        for rama in ['developer', 'main']:
            self.assertEqual(0, self.publicar('refs/heads/' + rama))
        for rama in ['develop', 'feature/prueba', 'dependabot/npm/paquete', 'developer/otra']:
            self.assertEqual(1, self.publicar('refs/heads/' + rama))

    def test_permite_retirar_ramas_adicionales(self):
        self.assertEqual(0, self.publicar('refs/heads/dependabot/npm/paquete', '0' * 40))

    def test_candidata_es_etiqueta_y_no_rama(self):
        self.assertEqual(0, self.publicar('refs/tags/v1.0.0-rc.1'))


if __name__ == '__main__':
    unittest.main()
