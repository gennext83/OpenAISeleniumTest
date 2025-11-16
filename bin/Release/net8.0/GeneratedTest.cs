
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


[TestFixture]
public class GeneratedTest
{
    public IWebDriver driver;
    public ExtentReports extent;
    public ExtentTest test;

    [SetUp]
    public void Setup()
    {
        string reportsFolder = @"D:\OpenAiSeleniumExecutor\OpenAiSeleniumExecutor\Reports";
        if (!Directory.Exists(reportsFolder))
            Directory.CreateDirectory(reportsFolder);

        string reportPath = Path.Combine(reportsFolder, "TestReport.html");
        var htmlReporter = new ExtentSparkReporter(reportPath);
        extent = new ExtentReports();
        extent.AttachReporter(htmlReporter);

        driver = new ChromeDriver();
        driver.Manage().Window.Maximize();
        driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
        driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(10);
    }


    [Test]
    public void YouTubeSearch() 
    {
        try
        {
            test = extent.CreateTest("YouTube Search");
            driver.Navigate().GoToUrl("https://www.youtube.com");
test.Info("Opened YouTube");

System.Threading.Thread.Sleep(3000);

var searchBox = driver.FindElement(By.CssSelector("input#search"));
searchBox.SendKeys("Selenium C# tutorial");
test.Info("Typed 'Selenium C# tutorial' into search input");

searchBox.SendKeys(Keys.Enter);
test.Info("Pressed Enter");

System.Threading.Thread.Sleep(3000);

var secondResult = driver.FindElement(By.CssSelector("ytd-video-renderer a#video-title:nth-of-type(2)"));
secondResult.Click();
test.Info("Clicked on the 2nd search result link");
        }
        catch (Exception ex)
        {
            test.Fail("Test execution failed: " + ex.Message);
            throw;
        }
    }


    [Test]
    public void NavigateToTheDevicesPage() 
    {
        try
        {
            test = extent.CreateTest("Navigate to the Devices page");
            driver.Navigate().GoToUrl("https://vantage-qa.dev.trimarkassoc.com/");
test.Info("Opened the URL.");

WebDriverWait wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
wait.Until(d => d.FindElement(By.Id("cphMain_txtUsername")).Displayed);
test.Info("Waited for the username input to be visible.");

driver.FindElement(By.Id("cphMain_txtUsername")).SendKeys("ajain@trimarkassoc.com");
test.Info("Typed 'ajain@trimarkassoc.com' into the username input.");

driver.FindElement(By.Id("cphMain_txtPassword")).SendKeys("Abhi1156@1ag");
test.Info("Typed 'Abhi1156@1ag' into the password input.");

driver.FindElement(By.Id("cphMain_btnLogIn")).Click();
test.Info("Clicked on the login button.");

wait.Until(d => d.FindElement(By.XPath("//*[@id='fullscreen']/div[1]/div[1]/ol/li")).Displayed);
test.Info("Waited for the element to be visible after login.");

driver.FindElement(By.Id("MainContent_ctl01_gvCompanies_lnkSites_33")).Click();
test.Info("Clicked on the link to sites.");

Thread.Sleep(10000);
test.Info("Waited for 10 seconds.");

driver.FindElement(By.XPath("//*[@id='MainContent_ctl01_gvSites_lnkDevices_1']/span")).Click();
test.Info("Clicked on the link to devices.");

Thread.Sleep(10000);
test.Info("Waited for 10 seconds.");
        }
        catch (Exception ex)
        {
            test.Fail("Test execution failed: " + ex.Message);
            throw;
        }
    }



    [TearDown]
    public void TearDown()
    {
        if (driver != null)
        {
            driver.Quit();
        }
        if (extent != null)
        {
            extent.Flush();
        }
    }
}
