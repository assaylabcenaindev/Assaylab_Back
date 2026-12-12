import pathlib
import os
import shutil
import subprocess
import unittest


SCRIPT = pathlib.Path(__file__).resolve().parents[1] / 'receive.sh'
SHA = 'a' * 40
BASH = 'bash'
if os.name == 'nt':
    git = shutil.which('git')
    if git:
        BASH = str(pathlib.Path(git).parents[1] / 'bin' / 'bash.exe')


class DeploymentBoundaryTests(unittest.TestCase):
    def invoke(self, environment, component, command):
        return subprocess.run([BASH, SCRIPT.as_posix(), environment, component,
                               command, '--validate-only'], capture_output=True)

    def test_all_authorized_environment_component_pairs(self):
        for environment in ('staging', 'production'):
            for component in ('backend', 'frontend'):
                with self.subTest(environment=environment, component=component):
                    self.assertEqual(0, self.invoke(environment, component,
                                                   f'deploy {SHA} 42').returncode)

    def test_rejects_other_environments_and_components(self):
        for environment, component in (('../production', 'backend'), ('prod', 'backend'),
                                       ('staging', 'shell'), ('staging', '../frontend')):
            with self.subTest(environment=environment, component=component):
                self.assertEqual(64, self.invoke(environment, component,
                                                f'deploy {SHA} 42').returncode)

    def test_rejects_shell_commands_paths_and_malformed_identifiers(self):
        commands = ['bash', 'id', f'deploy {SHA} 1; id', f'deploy {SHA} 1\nid',
                    f'deploy {SHA} 0', f'deploy {SHA} -1', 'deploy ../x 1',
                    f'deploy {SHA} 1 extra', f'deploy {SHA.upper()} 1',
                    f'deploy {SHA[:-1]} 1', f'deploy {SHA} 1234567890123456']
        for command in commands:
            with self.subTest(command=command):
                self.assertEqual(64, self.invoke('staging', 'backend', command).returncode)


if __name__ == '__main__':
    unittest.main()
