using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

namespace OpenAiSeleniumExecutor.Helpers
{
    public class CodeRunner
    {
        public Assembly Compile(string code)
        {
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "GeneratedTest.cs"), code);

            var syntaxTree = CSharpSyntaxTree.ParseText(code);

            string net8RefPath = @"C:\Program Files\dotnet\packs\Microsoft.NETCore.App.Ref\8.0.10\ref\net8.0\";

            var references = Directory.GetFiles(net8RefPath, "*.dll")
                                      .Select(dll => MetadataReference.CreateFromFile(dll))
                                      .ToList();

            // Add NuGet DLLs
            references.Add(MetadataReference.CreateFromFile(@"C:\Users\gen_n\.nuget\packages\nunit\3.14.0\lib\netstandard2.0\NUnit.Framework.dll"));
            references.Add(MetadataReference.CreateFromFile(@"C:\Users\gen_n\.nuget\packages\selenium.webdriver\4.35.0\lib\netstandard2.0\WebDriver.dll"));
            references.Add(MetadataReference.CreateFromFile(@"C:\Users\gen_n\.nuget\packages\extentreports\5.0.4\lib\netstandard2.0\ExtentReports.dll"));
            //references.Add(MetadataReference.CreateFromFile(@"C:\Users\gen_n\.nuget\packages\dotnet.seleniumextras.waithelpers\3.11.0\lib\netstandard2.0\DotNetSeleniumExtras.WaitHelpers.dll"));

            var compilation = CSharpCompilation.Create(
                Path.GetRandomFileName(),
                new[] { syntaxTree },
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            );

            using var ms = new MemoryStream();
            var result = compilation.Emit(ms);

            if (!result.Success)
            {
                var failures = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error);
                throw new Exception("Compilation failed:\n" + string.Join("\n", failures));
            }

            ms.Seek(0, SeekOrigin.Begin);
            return Assembly.Load(ms.ToArray());
        }
    }
}
