using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>
    /// Сторож сборки. Срабатывает при любом способе сборки, даже через File → Build Profiles:
    /// версия для игроков не соберётся, если в неё попало что-то из инструментов разработчика.
    /// </summary>
    internal sealed class BuildChecks : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            string problem = ProjectCheck.FirstProblem();
            if (problem != null) throw new BuildFailedException(problem);
            if (DeveloperEdition.Building) return;
            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(report.summary.platformGroup));
            if (Array.IndexOf(defines.Split(';'), DeveloperEdition.Define) >= 0)
                throw new BuildFailedException("В настройках проекта включён символ " + DeveloperEdition.Define +
                                               ". Уберите его: Project Settings → Player → Scripting Define Symbols. Версию разработчика собирает меню Monster Mart.");
            foreach (Assembly a in CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies))
                if (a.name.StartsWith("MonsterMart.Developer", StringComparison.Ordinal))
                    throw new BuildFailedException("В версию для игроков попала сборка кода " + a.name + ". У неё должно стоять условие " + DeveloperEdition.Define + ".");
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (DeveloperEdition.Building || report.summary.platform != BuildTarget.Android) return;
            string file = report.summary.outputPath;
            if (!File.Exists(file)) return;
            List<string> found = ReleaseInspector.Inspect(file);
            if (found.Count > 0) throw new BuildFailedException("В версии для игроков найдены следы инструментов разработчика:\n" + string.Join("\n", found.ToArray()));
            List<string> permissions = ReleaseInspector.Permissions(file);
            Debug.Log("Проверка готового файла: инструментов разработчика в нём нет. Разрешения: " +
                      (permissions.Count == 0 ? "ни одного." : string.Join(", ", permissions.ToArray())));
        }
    }
}
