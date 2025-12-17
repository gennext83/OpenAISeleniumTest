using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using OpenQA.Selenium.BiDi.Input;

namespace OpenAiSeleniumExecutor.Helpers
{
    public class OpenAiHelper
    {
        private readonly string _apiKey;

        public OpenAiHelper()
        {
            _apiKey = "Your APi Key";
        }

        public async Task<string> ConvertStepsToCodeAsync(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File not found: {filePath}");

            string instructions = File.ReadAllText(filePath);

            var scenarios = instructions.Split(new[] { "### TestCase:" }, StringSplitOptions.RemoveEmptyEntries)
                                        .Select(s => s.Trim())
                                        .ToList();

            if (!scenarios.Any())
                throw new Exception("No test cases found in steps.txt.");

            var testMethods = new StringBuilder();

            foreach (var scenario in scenarios)
            {
                var lines = scenario.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                var firstLine = lines.First().Trim();
                var steps = string.Join("\n", lines.Skip(1));

                // STRICT PROMPT
                string systemPrompt = @"
You convert plain-English test steps into Selenium WebDriver C# code.

STRICT RULES:
- NEVER use SeleniumExtras.WaitHelpers or ExpectedConditions.
- NEVER reference SeleniumExtras namespace.
- Any waits must use lambda waits such as:
    new WebDriverWait(driver, TimeSpan.FromSeconds(10)).Until(d => d.FindElement(By.Id(""id"")).Displayed);
- Only output executable code lines inside a test method.
- Assume 'driver' and 'test' already exist.
- Log steps using: test.Info(""..."");
- Do NOT create ExtentTest instances.
- Do NOT generate using statements, classes, or namespaces.
";

                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

                var payload = new
                {
                    model = "gpt-4o-mini",
                    messages = new object[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = steps }
                    },
                    temperature = 0.0
                };

                var json = new StringContent(
                    Newtonsoft.Json.JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await client.PostAsync("https://api.openai.com/v1/chat/completions", json);
                response.EnsureSuccessStatusCode();

                string raw = await response.Content.ReadAsStringAsync();
                var parsed = JObject.Parse(raw);
                string code = parsed["choices"]?[0]?["message"]?["content"]?.ToString();

                if (string.IsNullOrEmpty(code))
                    throw new Exception("No code received for test: " + firstLine);

                // REMOVE ```csharp wrappers
                code = code.Replace("```csharp", "").Replace("```", "").Trim();

                // 🔥 AUTO SANITIZER — REMOVES ALL SELENIUMEXTRAS OUTPUT
                code = CleanInvalidCode(code);

                string methodName = SanitizeName(firstLine);

                testMethods.AppendLine($@"
    [Test]
    public void {methodName}()
    {{
        try
        {{
            test.Info(""Starting test: {firstLine}"");
            {code}
        }}
        catch (Exception ex)
        {{
            test.Fail(""Error: "" + ex.Message);
            throw;
        }}
    }}
");
            }

            string usings = @"
using System;
using System.Linq;
using System.Threading;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using AventStack.ExtentReports;
using NUnit.Framework;
using System.IO;
";

            string template = $@"
[TestFixture]
public class GeneratedTest
{{
    public IWebDriver driver;
    public ExtentReports extent;
    public ExtentTest test;

    [SetUp]
    public void Setup()
    {{
        driver = new ChromeDriver();
        driver.Manage().Window.Maximize();
        driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
        driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(10);
    }}

{testMethods}

    [TearDown]
    public void TearDown()
    {{
        try {{ driver?.Quit(); }} catch {{}}
    }}
}}
";

            return usings + "\n" + template;
        }

        // 🔧 Removes SeleniumExtras automatically & fixes patterns
        private string CleanInvalidCode(string code)
        {
            // Remove SeleniumExtras completely
            code = Regex.Replace(code, @"SeleniumExtras[\s\S]*?\)", "/* Removed SeleniumExtras call */");

            // Remove ExpectedConditions
            code = Regex.Replace(code, @"ExpectedConditions\.[A-Za-z0-9_]+", "/* Removed ExpectedConditions */");

            // Remove using SeleniumExtras.* lines
            code = Regex.Replace(code, @"using\s+SeleniumExtras[^\n]+", "");

            return code;
        }

        private string SanitizeName(string title)
        {
            string cleaned = Regex.Replace(title, @"[^a-zA-Z0-9]", " ");
            var words = cleaned.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join("", words.Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
        }
    }
}
