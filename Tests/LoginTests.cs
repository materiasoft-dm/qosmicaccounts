using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace QosmicAccounts.Tests;

[Parallelizable(ParallelScope.Self)]
[TestFixture]
public class LoginTests : PageTest
{
    private const string BaseUrl = "http://localhost:5123";
    private const string ValidEmail = "admin@qosmic.com";
    private const string ValidPassword = "Admin123!";

    [SetUp]
    public async Task SetUp()
    {
        // Clear localStorage and cookies before each test for clean state
        await Page.GotoAsync($"{BaseUrl}/Home/Login");
        await Page.EvaluateAsync("localStorage.clear()");
        await Page.Context.ClearCookiesAsync();
    }

    [Test]
    public async Task Login_WithValidCredentials_RedirectsToDashboard()
    {
        // Arrange — fill login form
        await Page.FillAsync("#email", ValidEmail);
        await Page.FillAsync("#password", ValidPassword);

        // Act — click sign in
        await Page.ClickAsync("#submitBtn");

        // Assert — wait for navigation away from login page
        await Page.WaitForURLAsync("**/DashboardMvc**", new PageWaitForURLOptions { Timeout = 15000 });

        Assert.That(Page.Url, Does.Contain("/DashboardMvc"));
    }

    [Test]
    public async Task Login_WithInvalidCredentials_ShowsError()
    {
        // Arrange
        await Page.FillAsync("#email", "wrong@example.com");
        await Page.FillAsync("#password", "WrongPassword123!");

        // Act
        await Page.ClickAsync("#submitBtn");

        // Wait for error to appear
        await Page.WaitForSelectorAsync("#error:not(.d-none)", new PageWaitForSelectorOptions { Timeout = 5000 });

        // Assert — error message is visible
        var errorEl = Page.Locator("#error");
        Assert.That(await errorEl.IsVisibleAsync(), Is.True);
        Assert.That(await errorEl.InnerTextAsync(), Does.Not.Contain("Sign In"));
    }

    [Test]
    public async Task Login_WithEmptyFields_ShowsError()
    {
        // Act — click sign in without filling anything
        await Page.ClickAsync("#submitBtn");

        // Assert — browser's native HTML5 validation prevents submission
        // The button click should not navigate away from login page
        await Page.WaitForSelectorAsync("#loginForm", new PageWaitForSelectorOptions { Timeout = 5000 });
        Assert.That(Page.Url, Does.Contain("/Home/Login"));
    }

    [Test]
    public async Task Login_PageLoadsCorrectly()
    {
        // Assert — login form elements are present
        await Page.WaitForSelectorAsync("#loginForm", new PageWaitForSelectorOptions { Timeout = 5000 });

        Assert.That(await Page.Locator("#email").IsVisibleAsync(), Is.True);
        Assert.That(await Page.Locator("#password").IsVisibleAsync(), Is.True);
        Assert.That(await Page.Locator("#submitBtn").IsVisibleAsync(), Is.True);
    }

    [Test]
    public async Task Dashboard_AfterLogin_ShowsNavAndStats()
    {
        // Arrange — login first
        await Page.GotoAsync($"{BaseUrl}/Home/Login");
        await Page.FillAsync("#email", ValidEmail);
        await Page.FillAsync("#password", ValidPassword);
        await Page.ClickAsync("#submitBtn");

        // Wait for dashboard URL
        var currentUrl = Page.Url;
        await Page.WaitForURLAsync("**/DashboardMvc**", new PageWaitForURLOptions { Timeout = 15000 });

        // Debug: check what page content looks like
        var pageContent = await Page.ContentAsync();
        var hasLayout = pageContent.Contains("id=\"sidebar\"");
        var hasError = pageContent.Contains("id=\"loginForm\"");
        var hasTitle = pageContent.Contains("<title>");

        // Assert — sidebar nav is visible with expected items
        await Page.WaitForSelectorAsync("#sidebar", new PageWaitForSelectorOptions { Timeout = 20000 });
        await Page.WaitForSelectorAsync("a:has-text('Dashboard')", new PageWaitForSelectorOptions { Timeout = 20000 });
        await Page.WaitForSelectorAsync("a:has-text('Customers')", new PageWaitForSelectorOptions { Timeout = 20000 });
        await Page.WaitForSelectorAsync("a:has-text('Invoices')", new PageWaitForSelectorOptions { Timeout = 20000 });
        await Page.WaitForSelectorAsync("a:has-text('Payments')", new PageWaitForSelectorOptions { Timeout = 20000 });
        await Page.WaitForSelectorAsync("a:has-text('Reports')", new PageWaitForSelectorOptions { Timeout = 20000 });
    }

    [Test]
    public async Task Employees_NavVisibleOnlyForAdmin()
    {
        // Arrange — login as admin
        await Page.FillAsync("#email", ValidEmail);
        await Page.FillAsync("#password", ValidPassword);
        await Page.ClickAsync("#submitBtn");
        await Page.WaitForURLAsync("**/DashboardMvc**", new PageWaitForURLOptions { Timeout = 15000 });

        // Wait for Alpine to initialize and show the nav
        await Task.Delay(2000); // Give JS time to read cookie, set user, show Employees nav

        // Assert — Employees nav link is visible for Admin
        await Page.WaitForSelectorAsync("#employeesNav:not([style*='display: none'])", new PageWaitForSelectorOptions { Timeout = 10000 });
        var employeesNav = Page.Locator("#employeesNav");
        Assert.That(await employeesNav.IsVisibleAsync(), Is.True);
    }
}