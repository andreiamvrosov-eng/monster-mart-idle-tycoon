"""Компилирует скрипты проекта компилятором и библиотеками установленной Unity. Лицензия и запуск редактора не нужны.

  python3 Tools/unity_compile.py "<папка Unity>/Editor/Data"

Нужен модуль Android: папка PlaybackEngines/AndroidPlayer внутри Editor/Data. Проверяются версии RELEASE и DEVELOPER:
код для телефона, код для редактора, меню «Monster Mart» и тесты. Ещё раз проверяется редактор на Windows, в котором
модуль Android не установлен: проект должен открываться и без него. Настоящую сборку в Unity это не заменяет.
"""
import glob
import json
import os
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor

PROJECT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../UnityProject'))
SCRIPTS = PROJECT + '/Assets/MonsterMart'
PLAYER = ['NET_STANDARD_2_0', 'NET_STANDARD', 'NET_STANDARD_2_1', 'NETSTANDARD', 'NETSTANDARD2_1']
FRAMEWORK = ['NET_4_6', 'NET_UNITY_4_8', 'UNITY_EDITOR', 'UNITY_EDITOR_64', 'ENABLE_MONO']
ANDROID = ['PLATFORM_ANDROID', 'UNITY_ANDROID', 'UNITY_ANDROID_API', 'ENABLE_IL2CPP']
WINDOWS = ['PLATFORM_STANDALONE', 'PLATFORM_STANDALONE_WIN', 'UNITY_STANDALONE', 'UNITY_STANDALONE_WIN', 'UNITY_EDITOR_WIN']


def find(pattern):
    return sorted(glob.glob(pattern, recursive=True))


def version_defines():
    """Символы вида UNITY_6000_3_OR_NEWER по версии из ProjectVersion.txt."""
    text = open(PROJECT + '/ProjectSettings/ProjectVersion.txt', encoding='utf-8').readline()
    major, minor, patch = text.split(':')[1].strip().split('f')[0].split('.')
    old = [f'UNITY_{y}_{r}_OR_NEWER' for y in range(2017, 2024) for r in range(1, 5)]
    new = [f'UNITY_{major}_{r}_OR_NEWER' for r in range(int(minor) + 1)]
    return [f'UNITY_{major}', f'UNITY_{major}_{minor}', f'UNITY_{major}_{minor}_{patch}', 'UNITY_5_3_OR_NEWER', *old, *new,
            'ENABLE_LEGACY_INPUT_MANAGER', 'CSHARP_7_3_OR_NEWER']


def sources(folder):
    """Скрипты папки без вложенных сборок и скрытых папок с тильдой."""
    nested = [os.path.dirname(f) + os.sep for f in find(folder + '/**/*.asmdef') + find(folder + '/**/*.asmref') if os.path.dirname(f) != folder]
    return [f for f in find(folder + '/**/*.cs') if '~' not in f[len(folder):] and not f.startswith(tuple(nested))]


class Compiler:
    def __init__(self, data, out):
        self.data, self.out, self.failed = data, out, False
        self.packages = data + '/Resources/PackageManager/BuiltInPackages'
        android = data + '/PlaybackEngines/AndroidPlayer'
        if not os.path.isdir(self.packages) or not os.path.isdir(android):
            sys.exit('Не найдены файлы Unity с модулем Android в ' + data)
        off = self.disabled_modules()

        def enabled(dll):
            name = os.path.basename(dll)[:-4]
            return not (name.startswith('UnityEngine.') and name.endswith('Module') and name[12:-6].lower() in off)

        self.standard = [data + '/NetStandard/ref/2.1.0/netstandard.dll'] + find(data + '/NetStandard/compat/2.1.0/shims/**/*.dll')
        self.framework = find(data + '/UnityReferenceAssemblies/unity-4.8-api/*.dll') + find(data + '/UnityReferenceAssemblies/unity-4.8-api/Facades/*.dll')
        self.player = [f for f in find(android + '/Variations/il2cpp/Managed/UnityEngine.*.dll') if enabled(f)]
        self.editor = [f for f in find(data + '/Managed/UnityEngine/*.dll') if enabled(f)]
        self.extension = [android + '/UnityEditor.Android.Extensions.dll']
        self.nunit = find(self.packages + '/com.unity.ext.nunit/**/nunit.framework.dll')

    def disabled_modules(self):
        """Модули движка, которых нет в manifest.json: Unity не подключает их к скриптам."""
        used, queue = set(), list(json.load(open(PROJECT + '/Packages/manifest.json', encoding='utf-8'))['dependencies'])
        while queue:
            name = queue.pop()
            info = f'{self.packages}/{name}/package.json'
            if name not in used and os.path.exists(info):
                queue += json.load(open(info, encoding='utf-8')).get('dependencies', {})
            used.add(name)
        prefix = 'com.unity.modules.'
        return {n[len(prefix):] for n in os.listdir(self.packages) if n.startswith(prefix) and n not in used}

    def build(self, group, name, folder, references, defines, unsafe=False):
        target = f'{self.out}/{group}'
        os.makedirs(target, exist_ok=True)
        dll, response, files = f'{target}/{name}.dll', f'{target}/{name}.rsp', sources(folder)
        options = ['-target:library', f'-out:"{dll}"', '-nostdlib+', '-nologo', '-langversion:9.0', '-deterministic', '-optimize+', '-utf8output',
                   '-preferreduilang:en-US', '-warn:4', '-nowarn:0169,0649,0282,1701,1702', '-unsafe' + ('+' if unsafe else '-')]
        with open(response, 'w', encoding='utf-8') as f:
            f.write('\n'.join(options + ['-define:' + d for d in defines] + [f'-r:"{r}"' for r in references] + [f'"{x}"' for x in files]))
        dotnet = find(self.data + '/NetCoreRuntime/dotnet*')[0]
        result = subprocess.run([dotnet, self.data + '/DotNetSdkRoslyn/csc.dll', '-noconfig', '@' + response], capture_output=True, text=True, encoding='utf-8')
        lines = (result.stdout + result.stderr).splitlines()
        errors, warnings = [x for x in lines if 'error ' in x], [x for x in lines if 'warning CS' in x]
        self.failed |= result.returncode != 0
        report = [f'{group:22} {name:23} файлов {len(files):3}   ошибок {len(errors)}   предупреждений {len(warnings)}']
        ours = [x for x in errors + warnings if SCRIPTS in x] or errors[:5]
        print('\n'.join(report + ['    ' + x.replace(SCRIPTS + '/', '') for x in ours[:40]]), flush=True)
        return [dll] if result.returncode == 0 else []

    def game(self, group, engine, defines):
        core = self.build(group, 'MonsterMart.Core', SCRIPTS + '/Scripts/Core', self.standard, defines)
        ui = self.build(group, 'UnityEngine.UI', self.packages + '/com.unity.ugui/Runtime/UGUI', self.standard + engine, defines)
        return core, core + ui + self.build(group, 'MonsterMart.Game', SCRIPTS + '/Scripts/Game', self.standard + engine + core + ui, defines)

    def edition(self, name, extra, android=True):
        base, editor = version_defines() + (ANDROID if android else WINDOWS) + extra, self.editor + (self.extension if android else [])
        if android:
            self.game(name + ', телефон', self.player, base + PLAYER)
        group, tests = name + ', редактор', self.packages + '/com.unity.test-framework'
        core, game = self.game(group, editor, base + PLAYER + FRAMEWORK[2:])
        engine, defines = self.framework + editor, base + FRAMEWORK
        menu = self.build(group, 'MonsterMart.Editor', SCRIPTS + '/Editor', engine + game, defines)
        defines, engine = defines + ['UNITY_INCLUDE_TESTS'], engine + self.nunit
        runner = self.build(group, 'UnityEngine.TestRunner', tests + '/UnityEngine.TestRunner', engine, defines, True)
        runner += self.build(group, 'UnityEditor.TestRunner', tests + '/UnityEditor.TestRunner', engine + runner + find(self.data + '/Managed/Unity.Cecil*.dll'), defines, True)
        self.build(group, 'MonsterMart.Tests', SCRIPTS + '/Tests/EditMode', engine + core + menu + runner, defines)


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    with tempfile.TemporaryDirectory() as out, ThreadPoolExecutor(3) as pool:
        compiler = Compiler(os.path.abspath(sys.argv[1]).replace('\\', '/'), out)
        list(pool.map(lambda e: compiler.edition(*e), [('RELEASE', []), ('DEVELOPER', ['MM_DEVELOPER']), ('Без Android', [], False)]))
    print('Есть ошибки.' if compiler.failed else 'Всё собралось.')
    sys.exit(compiler.failed)


if __name__ == '__main__':
    main()
