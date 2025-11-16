using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace OpenAiSeleniumExecutor.Helpers
{
    public class OpenAiHelper
    {
        private readonly string _apiKey;

        public OpenAiHelper()
        {
            // Replace with your valid OpenAI API key
            _apiKey = "Your OpenAI API Key ";
        }

        public async Task<string> ConvertStepsToCodeAsync(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File not found: {filePath}");

            string instructions = File.ReadAllText(filePath);

            // Split into multiple test cases using ### TestCase marker
            var scenarios = instructions.Split(new[] { "### TestCase:" }, StringSplitOptions.RemoveEmptyEntries)
                                        .Select(s => s.Trim())
                                        .ToList();

            if (!scenarios.Any())
                throw new Exception("No test cases found in steps.txt. Use '### TestCase:' to define cases.");

            var testMethods = new StringBuilder();

            foreach (var scenario in scenarios)
            {
                var lines = scenario.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                var firstLine = lines.First().Trim();
                var steps = string.Join("\n", lines.Skip(1));

                string systemPrompt = @"
You are an assistant that converts plain-English test steps into executable C# Selenium NUnit code.
Rules:
- Do NOT include using statements, class declarations, or attributes.
- Only return valid code lines inside a test method.
- Assume WebDriver 'driver' and ExtentTest 'test' already exist.
- Do NOT use SeleniumExtras or any external helper libraries.
- Use standard Selenium methods like FindElement, WebDriverWait with lambdas, Click, SendKeys.
- Use test.Info() logging for each step.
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

                string result = await response.Content.ReadAsStringAsync();
                var parsed = JObject.Parse(result);
                string code = parsed["choices"]?[0]?["message"]?["content"]?.ToString();

                if (string.IsNullOrEmpty(code))
                    throw new Exception("OpenAI did not return any code for scenario: " + firstLine);

                code = code.Replace("```csharp", "").Replace("```", "").Trim();

                string methodName = SanitizeName(firstLine);

                testMethods.AppendLine($@"
    [Test]
    public void {methodName}() 
    {{
        try
        {{
            test = extent.CreateTest(""{firstLine}"");
            {code}
        }}
        catch (Exception ex)
        {{
            test.Fail(""Test execution failed: "" + ex.Message);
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
using AventStack.ExtentReports.Reporter;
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
        string reportsFolder = @""D:\OpenAiSeleniumExecutor\OpenAiSeleniumExecutor\Reports"";
        if (!Directory.Exists(reportsFolder))
            Directory.CreateDirectory(reportsFolder);

        string reportPath = Path.Combine(reportsFolder, ""TestReport.html"");
        var htmlReporter = new ExtentSparkReporter(reportPath);
        extent = new ExtentReports();
        extent.AttachReporter(htmlReporter);

        driver = new ChromeDriver();
        driver.Manage().Window.Maximize();
        driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
        driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(10);
    }}

{testMethods}

    [TearDown]
    public void TearDown()
    {{
        if (driver != null)
        {{
            driver.Quit();
        }}
        if (extent != null)
        {{
            extent.Flush();
        }}
    }}
}}
";

            return (usings + "\n" + template);
        }

        private string SanitizeName(string title)
        {
            string cleaned = Regex.Replace(title, @"[^a-zA-Z0-9]", " ");
            var words = cleaned.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join("", words.Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
        }
    }
}
