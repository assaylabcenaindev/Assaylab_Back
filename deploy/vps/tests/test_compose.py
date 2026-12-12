import json
import os
import pathlib
import subprocess
import tempfile
import unittest


COMPOSE = pathlib.Path(__file__).resolve().parents[1] / 'compose.yml'


class ComposeIsolationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with tempfile.TemporaryDirectory(prefix='assaylab-compose-') as temporary:
            root = pathlib.Path(temporary)
            (root / 'api.env').write_text('', encoding='utf-8')
            (root / 'dataprotection.pfx').touch()
            environment = dict(os.environ)
            environment.update({
                'ENVIRONMENT': 'staging',
                'POSTGRES_IMAGE': 'postgres:17-alpine',
                'POSTGRES_ADMIN_PASSWORD': 'synthetic-validation-only',
                'API_IMAGE': 'assaylab-api:validation',
                'MIGRATOR_IMAGE': 'assaylab-migrator:validation',
                'PROVISIONING_IMAGE': 'assaylab-provisioning:validation',
                'WEB_IMAGE': 'assaylab-web:validation',
                'WEB_PORT': '18080',
                'API_ENV_FILE': (root / 'api.env').as_posix(),
                'CERTIFICATE_FILE': (root / 'dataprotection.pfx').as_posix(),
            })
            result = subprocess.run(['docker', 'compose', '--profile', '*', '-f',
                                     str(COMPOSE), 'config', '--format', 'json'],
                                    env=environment, capture_output=True, check=True)
            cls.configuration = json.loads(result.stdout)

    def test_temporary_mounts_have_absolute_paths(self):
        for name, service in self.configuration['services'].items():
            for mount in service.get('tmpfs', []):
                with self.subTest(service=name, mount=mount):
                    self.assertTrue(mount.split(':', 1)[0].startswith('/'))

    def test_database_and_api_do_not_publish_ports(self):
        for name in ('postgres', 'api'):
            with self.subTest(service=name):
                self.assertFalse(self.configuration['services'][name].get('ports'))
        for port in self.configuration['services']['web']['ports']:
            self.assertEqual('127.0.0.1', port['host_ip'])
        self.assertTrue(self.configuration['networks']['database']['internal'])

    def test_services_drop_privileges_and_limit_writes(self):
        for name, service in self.configuration['services'].items():
            with self.subTest(service=name):
                self.assertTrue(service['read_only'])
                self.assertIn('ALL', service['cap_drop'])
                self.assertTrue(any(value.startswith('no-new-privileges')
                                    for value in service['security_opt']))


if __name__ == '__main__':
    unittest.main()
