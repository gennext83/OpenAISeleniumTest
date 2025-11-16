using NUnit.Framework;
using OpenAiSeleniumExecutor.Helpers;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using AventStack.ExtentReports;
using AventStack.ExtentReports.Reporter;

namespace OpenAiSeleniumExecutor.Tests
{
    [TestFixture]
    public class ExecutorTests
    {
        [Test]
        public void RunPlainEnglishSteps()
        {
            // Path to steps.txt
            string filePath = Path.Combine(AppContext.BaseDirectory, "Instructions", "steps.txt");
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File not found: {filePath}");

            // Convert steps into generated test code
            var helper = new OpenAiHelper();
            string code = helper.ConvertStepsToCodeAsync(filePath).GetAwaiter().GetResult();

            // Save generated test code for inspection
            string genPath = Path.Combine(AppContext.BaseDirectory, "Instructions", "GeneratedTest.cs");
            File.WriteAllText(genPath, code);
            Console.WriteLine($"Generated C# test saved at: {genPath}");

            // Compile generated code into assembly
            var runner = new CodeRunner();
            var assembly = runner.Compile(code);

            // Setup ExtentReports
            string reportsFolder = @"D:\OpenAiSeleniumExecutor\OpenAiSeleniumExecutor\Reports";
            if (!Directory.Exists(reportsFolder))
                Directory.CreateDirectory(reportsFolder);

            string reportPath = Path.Combine(reportsFolder, "TestReport.html");
            var htmlReporter = new ExtentSparkReporter(reportPath);
            var extent = new ExtentReports();
            extent.AttachReporter(htmlReporter);

            using (IWebDriver driver = new ChromeDriver())
            {
                driver.Manage().Window.Maximize();
                driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);

                // Load the GeneratedTest type from compiled assembly
                var testClassType = assembly.GetType("GeneratedTest");
                if (testClassType == null)
                    throw new Exception("GeneratedTest class not found in compiled assembly");

                // Create instance of the generated test class
                var testClass = Activator.CreateInstance(testClassType);

                // Inject driver and ExtentReports into the generated test class
                var driverField = testClassType.GetField("driver", BindingFlags.Public | BindingFlags.Instance);
                var testField = testClassType.GetField("test", BindingFlags.Public | BindingFlags.Instance);
                var extentField = testClassType.GetField("extent", BindingFlags.Public | BindingFlags.Instance);

                if (driverField != null)
                    driverField.SetValue(testClass, driver);
                if (extentField != null)
                    extentField.SetValue(testClass, extent);

                // Find all [Test] methods
                var testMethods = testClassType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                                               .Where(m => m.GetCustomAttributes(typeof(TestAttribute), false).Any())
                                               .ToList();

                foreach (var method in testMethods)
                {
                    ExtentTest extentTest = extent.CreateTest(method.Name);
                    if (testField != null)
                        testField.SetValue(testClass, extentTest);

                    try
                    {
                        Console.WriteLine($"\n--- Running Test: {method.Name} ---\n");
                        method.Invoke(testClass, null);
                        extentTest.Pass($"Test {method.Name} passed.");
                    }
                    catch (TargetInvocationException tie)
                    {
                        extentTest.Fail($"Test {method.Name} failed: {tie.InnerException?.Message}");
                        Console.WriteLine($"Test {method.Name} failed: {tie.InnerException?.Message}");
                        Console.WriteLine(tie.InnerException?.StackTrace);
                    }
                }
            }

            // Flush ExtentReports after browser closes
            extent.Flush();
            Console.WriteLine($"Report generated at: {reportPath}");
        }
    }
}
