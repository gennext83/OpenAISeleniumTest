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
            string filePath = Path.Combine(AppContext.BaseDirectory, "Instructions", "steps.txt");

            var helper = new OpenAiHelper();
            string code = helper.ConvertStepsToCodeAsync(filePath).GetAwaiter().GetResult();

            string genPath = Path.Combine(AppContext.BaseDirectory, "Instructions", "GeneratedTest.cs");
            File.WriteAllText(genPath, code);

            var runner = new CodeRunner();
            var assembly = runner.Compile(code);

            string reportsFolder = @"D:\OpenAiSeleniumExecutor\OpenAiSeleniumExecutor\Reports";
            Directory.CreateDirectory(reportsFolder);

            string reportPath = Path.Combine(reportsFolder, "TestReport.html");
            var htmlReporter = new ExtentSparkReporter(reportPath);
            var extent = new ExtentReports();
            extent.AttachReporter(htmlReporter);

            var testClassType = assembly.GetType("GeneratedTest");
            var testClass = Activator.CreateInstance(testClassType);

            var driverField = testClassType.GetField("driver");
            var testField = testClassType.GetField("test");
            var extentField = testClassType.GetField("extent");

            extentField.SetValue(testClass, extent);

            var testMethods = testClassType.GetMethods()
                                           .Where(m => m.GetCustomAttributes(typeof(TestAttribute), false).Any())
                                           .ToList();

            bool anyTestFailed = false;   // ← Track failures

            using (IWebDriver driver = new ChromeDriver())
            {
                driver.Manage().Window.Maximize();
                driverField.SetValue(testClass, driver);

                foreach (var method in testMethods)
                {
                    var testNode = extent.CreateTest(method.Name);
                    testField.SetValue(testClass, testNode);

                    try
                    {
                        Console.WriteLine($"\n--- Running Test: {method.Name} ---\n");

                        method.Invoke(testClass, null);
                        testNode.Pass("Test completed.");
                    }
                    catch (TargetInvocationException ex)
                    {
                        var actual = ex.InnerException ?? ex;

                        anyTestFailed = true;  // RECORD FAILURE

                        testNode.Fail(actual.Message);
                        testNode.Fail(actual.StackTrace);

                        Console.WriteLine($"FAILED: {method.Name} but CONTINUING...");
                    }
                }
            }

            extent.Flush();
            Console.WriteLine($"Report generated at: {reportPath}");

            // 🔥 FINAL RUNTIME RESULT (important)
            if (anyTestFailed)
                Assert.Fail("One or more scenarios FAILED. Check report for details.");

            Assert.Pass("All scenarios PASSED.");
        }
    }
}
