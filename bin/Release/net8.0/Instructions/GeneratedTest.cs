
using System;
using System.Linq;
using System.Threading;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using AventStack.ExtentReports;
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
            test.Info("Starting test: YouTube Search");
            test.Info("Open YouTube");
driver.Navigate().GoToUrl("https://www.youtube.com");

test.Info("Wait for 3 seconds");
System.Threading.Thread.Sleep(3000);

test.Info("Type 'Selenium C# tutorial' into the search input");
var searchBox = new WebDriverWait(driver, TimeSpan.FromSeconds(10)).Until(d => d.FindElement(By.XPath("//*[@id='center']/yt-searchbox/div[1]/form/input")));
searchBox.SendKeys("Selenium C# tutorial");

test.Info("Press Enter");
searchBox.SendKeys(Keys.Enter);

test.Info("Wait for 3 seconds");
System.Threading.Thread.Sleep(3000);

test.Info("Click on the 2nd search result link");
var secondResult = new WebDriverWait(driver, TimeSpan.FromSeconds(10)).Until(d => d.FindElement(By.CssSelector("ytd-video-renderer a#video-title:nth-of-type(2)")));
secondResult.Click();
        }
        catch (Exception ex)
        {
            test.Fail("Error: " + ex.Message);
            throw;
        }
    }


    [Test]
    public void NavigateToTheDevicesPage()
    {
        try
        {
            test.Info("Starting test: Navigate to the Devices page");
            driver.Navigate().GoToUrl("https://vantage-qa.dev.trimarkassoc.com/");
test.Info("Opened the URL.");

new WebDriverWait(driver, TimeSpan.FromSeconds(10)).Until(d => d.FindElement(By.Id("cphMain_txtUsername")).Displayed);
test.Info("Waited for the username input to be visible.");

driver.FindElement(By.Id("cphMain_txtUsername")).SendKeys("ajain@trimarkassoc.com");
test.Info("Typed the username.");

driver.FindElement(By.Id("cphMain_txtPassword")).SendKeys("Abhi1156@1ag");
test.Info("Typed the password.");

driver.FindElement(By.Id("cphMain_btnLogIn")).Click();
test.Info("Clicked the login button.");

new WebDriverWait(driver, TimeSpan.FromSeconds(20)).Until(d => d.FindElement(By.XPath("//*[@id='fullscreen']/div[1]/div[1]/ol/li")).Displayed);
test.Info("Waited for the element to be visible after login.");

driver.FindElement(By.Id("MainContent_ctl01_gvCompanies_lnkSites_33")).Click();
test.Info("Clicked on the sites link.");

Thread.Sleep(10000);
test.Info("Waited for 10 seconds.");

driver.FindElement(By.XPath("//*[@id='MainContent_ctl01_gvSites_lnkDevices_1']/span")).Click();
test.Info("Clicked on the devices link.");

Thread.Sleep(10000);
test.Info("Waited for 10 seconds.");
        }
        catch (Exception ex)
        {
            test.Fail("Error: " + ex.Message);
            throw;
        }
    }



    [TearDown]
    public void TearDown()
    {
        try { driver?.Quit(); } catch {}
    }
}
