using System;
using System.Collections.Generic;
using System.CommandLine.Parsing;
using System.CommandLine;
using System.IO;
using System.Linq;
using static KennDev.Core.Logger;

namespace KennDev;

internal static class KennDevConfigParser
{
    public static void HandleConfig(List<string> newArgsList, RootCommand rootCommand)
    {
        try
        {
            var configPath = newArgsList.Contains("--config-file")
                ? newArgsList.ElementAt(newArgsList.IndexOf("--config-file") + 1)
                : Path.Combine(Program.APP_DIR, "KennDev.config");
            if (File.Exists(configPath))
            {
                Log($"T?i file c?u hình: {configPath}");
                var configArgs = File
                    .ReadAllLines(configPath)
                    .Where(s => !string.IsNullOrEmpty(s) && !s.StartsWith('#'))
                    .SelectMany(s =>
                        {
                            var trimLine = s.Trim();
                            if (trimLine.StartsWith('-') && trimLine.Contains(' '))
                            {
                                var spaceIndex = trimLine.IndexOf(' ');
                                var paramsGroup = new[] { trimLine[..spaceIndex], trimLine[spaceIndex..] };
                                return paramsGroup.Where(s => !string.IsNullOrEmpty(s)).Select(s => s.Trim(' ').Trim('\"'));
                            }
                            return [trimLine.Trim('\"')];
                        }
                    );
                var configArgsResult = rootCommand.Parse(configArgs.ToArray());
                foreach (var item in configArgsResult.CommandResult.Children)
                {
                    if (item is OptionResult o)
                    {
                        if (!newArgsList.Contains("--" + o.Option.Name))
                        {
                            newArgsList.Add("--" + o.Option.Name);
                            newArgsList.AddRange(o.Tokens.Select(t => t.Value));
                        }
                    }
                }

                //Uu tiên dòng l?nh > uu tiên file c?u hình
                LogDebug("Tham s? dòng l?nh m?i: " + string.Join(" ", newArgsList));
            }
        }
        catch (Exception)
        {
            LogError("L?i d?c file c?u hình, b? qua");
        }
    }
}