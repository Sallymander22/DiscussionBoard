using System.Net;
using System.Text.RegularExpressions;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Tests.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DiscussionBoard.Tests.Messages;

/// <summary>
/// End-to-end positive and negative security tests for Private Messaging.
/// </summary>
public sealed class PrivateMessagingTests
{
    private static async Task SeedUsersAsync(AuthenticationWebTestFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Users.AddRange(
            new ApplicationUser
            {
                Id = "pm-alice",
                UserName = "alice",
                NormalizedUserName = "ALICE",
                Email = "alice@example.test",
                NormalizedEmail = "ALICE@EXAMPLE.TEST"
            },
            new ApplicationUser
            {
                Id = "pm-bob",
                UserName = "bob",
                NormalizedUserName = "BOB",
                Email = "bob@example.test",
                NormalizedEmail = "BOB@EXAMPLE.TEST"
            },
            new ApplicationUser
            {
                Id = "pm-charlie",
                UserName = "charlie",
                NormalizedUserName = "CHARLIE",
                Email = "charlie@example.test",
                NormalizedEmail = "CHARLIE@EXAMPLE.TEST"
            });
        await db.SaveChangesAsync();
    }

    private static async Task<string> TokenAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"", RegexOptions.IgnoreCase);
        if (!match.Success)
            match = Regex.Match(html, "value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"", RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Antiforgery token not found in {path}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, string token, params (string key, string value)[] fields)
    {
        var values = new List<KeyValuePair<string, string>> { new("__RequestVerificationToken", token) };
        values.AddRange(fields.Select(x => new KeyValuePair<string, string>(x.key, x.value)));
        return await client.PostAsync(path, new FormUrlEncodedContent(values));
    }

    [Fact]
    public async Task AuthenticatedUserCanSendViewAndMarkMessageRead()
    {
        using var factory = new AuthenticationWebTestFactory(enableTestUser: true);
        await factory.InitializeDatabaseAsync();
        await SeedUsersAsync(factory);

        using var alice = factory.AuthenticatedClient("pm-alice");
        var token = await TokenAsync(alice, "/Messages/Create");

        using var sendResponse = await PostAsync(alice, "/Messages/Create", token,
            ("Recipient", "bob"),
            ("Subject", "Hello Bob"),
            ("Body", "Secret message body"));

        Assert.Equal(HttpStatusCode.Redirect, sendResponse.StatusCode);

        int messageId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await db.PrivateMessages.AsNoTracking().SingleAsync();
            Assert.Equal("pm-alice", saved.SenderId);
            Assert.Equal("pm-bob", saved.RecipientId);
            Assert.Equal("Hello Bob", saved.Subject);
            Assert.Equal("Secret message body", saved.Body);
            Assert.False(saved.IsRead);
            messageId = saved.Id;
        }

        // Sender viewing Sent and Details must NOT mark message as read
        var sentHtml = await alice.GetStringAsync("/Messages/Sent");
        Assert.Contains("Hello Bob", sentHtml);

        var senderDetails = await alice.GetAsync($"/Messages/Details/{messageId}");
        Assert.Equal(HttpStatusCode.OK, senderDetails.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stillUnread = await db.PrivateMessages.AsNoTracking().SingleAsync(m => m.Id == messageId);
            Assert.False(stillUnread.IsRead);
        }

        // Recipient viewing Inbox and Details MUST mark message as read
        using var bob = factory.AuthenticatedClient("pm-bob");
        var inboxHtml = await bob.GetStringAsync("/Messages/Index");
        Assert.Contains("Hello Bob", inboxHtml);

        var recipientDetails = await bob.GetAsync($"/Messages/Details/{messageId}");
        Assert.Equal(HttpStatusCode.OK, recipientDetails.StatusCode);
        var detailsHtml = await recipientDetails.Content.ReadAsStringAsync();
        Assert.Contains("Secret message body", detailsHtml);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var nowRead = await db.PrivateMessages.AsNoTracking().SingleAsync(m => m.Id == messageId);
            Assert.True(nowRead.IsRead);
        }
    }

    [Fact]
    public async Task ThirdUserCannotReadOrSeeAnotherUsersPrivateMessage()
    {
        using var factory = new AuthenticationWebTestFactory(enableTestUser: true);
        await factory.InitializeDatabaseAsync();
        await SeedUsersAsync(factory);

        int messageId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var msg = new PrivateMessage
            {
                SenderId = "pm-alice",
                RecipientId = "pm-bob",
                Subject = "Confidential",
                Body = "Only for Alice and Bob"
            };
            db.PrivateMessages.Add(msg);
            await db.SaveChangesAsync();
            messageId = msg.Id;
        }

        using var charlie = factory.AuthenticatedClient("pm-charlie");

        var charlieInbox = await charlie.GetStringAsync("/Messages/Index");
        Assert.DoesNotContain("Confidential", charlieInbox);

        var charlieSent = await charlie.GetStringAsync("/Messages/Sent");
        Assert.DoesNotContain("Confidential", charlieSent);

        var unauthorizedView = await charlie.GetAsync($"/Messages/Details/{messageId}");
        Assert.Equal(HttpStatusCode.NotFound, unauthorizedView.StatusCode);
    }

    [Theory]
    [InlineData("/Messages/Index")]
    [InlineData("/Messages/Sent")]
    [InlineData("/Messages/Create")]
    [InlineData("/Messages/Details/1")]
    public async Task UnauthenticatedRequestsRedirectToLogin(string path)
    {
        using var factory = new AuthenticationWebTestFactory(enableTestUser: true);
        await factory.InitializeDatabaseAsync();

        using var anonymous = factory.Client();
        var response = await anonymous.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location?.ToString() ?? string.Empty);
    }

    [Theory]
    [InlineData("nonexistent-user", "Subject", "Body")]
    [InlineData("alice", "Self subject", "Self body")]
    [InlineData("bob", "", "Body without subject")]
    [InlineData("bob", "Subject without body", "")]
    public async Task InvalidOrSelfMessagesAreRejected(string recipient, string subject, string body)
    {
        using var factory = new AuthenticationWebTestFactory(enableTestUser: true);
        await factory.InitializeDatabaseAsync();
        await SeedUsersAsync(factory);

        using var alice = factory.AuthenticatedClient("pm-alice");
        var token = await TokenAsync(alice, "/Messages/Create");

        using var response = await PostAsync(alice, "/Messages/Create", token,
            ("Recipient", recipient),
            ("Subject", subject),
            ("Body", body));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Empty(await db.PrivateMessages.ToListAsync());
    }
}

