
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using IdeaCenterTests.DTOs;

namespace IdeaCenterTests
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:82";

        private static RestClient client = null!;
        private static string? lastCreatedIdeaId;
        private static string? createdIdeaTitle;

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            string email = Environment.GetEnvironmentVariable("IDEA_CENTER_EMAIL")!;
            string password = Environment.GetEnvironmentVariable("IDEA_CENTER_PASSWORD")!;

            using var loginClient = new RestClient(BaseUrl);

            var loginRequest = new RestRequest(
                "/api/User/Authentication", Method.Post);

            loginRequest.AddJsonBody(new
            {
                email = email,
                password = password
            });

            RestResponse loginResponse =
                await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                "Authentication failed");

            Assert.That(loginResponse.Content,
                Is.Not.Null.And.Not.Empty);

            using JsonDocument document =
                JsonDocument.Parse(loginResponse.Content!);

            string token = document.RootElement
                .GetProperty("accessToken").GetString()!;

            Assert.That(token, Is.Not.Null.And.Not.Empty);

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }


        [Test, Order(1)]
        public async Task CreateIdeaWithRequiredFields()
        {
            var idea = new IdeaDTO
            {
                Title = "Test Idea " + Guid.NewGuid().ToString("N")[..8],
                Description = "This is an automated API test idea.",
                Url = ""
            };

            var request = new RestRequest("/api/Idea/Create", Method.Post);
            request.AddJsonBody(idea);

            var response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully created!"));
            createdIdeaTitle = idea.Title;


         

        }
        [Test, Order(2)]
        public async Task GetAllIdeas()
        {
            var request = new RestRequest("/api/Idea/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            using JsonDocument document = JsonDocument.Parse(response.Content!);

            JsonElement ideas = document.RootElement;

            Assert.That(ideas.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(ideas.GetArrayLength(), Is.GreaterThan(0));

            var createdIdea = ideas.EnumerateArray()
                .FirstOrDefault(i => i.GetProperty("title").GetString() == createdIdeaTitle);

            Assert.That(createdIdea.ValueKind, Is.EqualTo(JsonValueKind.Object));

            lastCreatedIdeaId = createdIdea.GetProperty("id").GetString();

            Assert.That(lastCreatedIdeaId, Is.Not.Null.And.Not.Empty);
        }

        [Test, Order(3)]
        public async Task EditLastCreatedIdea()
        {
            var editedIdea = new IdeaDTO
            {
                Title = "Edited Idea " + Guid.NewGuid().ToString("N")[..8],
                Description = "This idea has been successfully edited.",
                Url = ""
            };

            var request = new RestRequest("/api/Idea/Edit", Method.Put);

            request.AddQueryParameter("ideaId", lastCreatedIdeaId!);
            request.AddJsonBody(editedIdea);

            var response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.Msg, Is.EqualTo("Edited successfully"));
        }

        [Test, Order(4)]
        public async Task DeleteLastCreatedIdea()
        {
            var request = new RestRequest("/api/Idea/Delete", Method.Delete);

            request.AddQueryParameter("ideaId", lastCreatedIdeaId!);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Does.Contain("The idea is deleted!"));
        }

        [Test, Order(5)]
        public async Task CreateIdeaWithoutRequiredFields()
        {
            var idea = new IdeaDTO
            {
                Title = "",
                Description = "",
                Url = ""
            };

            var request = new RestRequest("/api/Idea/Create", Method.Post);

            request.AddJsonBody(idea);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public async Task EditNonExistingIdea()
        {
            var idea = new IdeaDTO
            {
                Title = "Non-existing idea",
                Description = "Trying to edit a non-existing idea.",
                Url = ""
            };

            var request = new RestRequest("/api/Idea/Edit", Method.Put);

            request.AddQueryParameter("ideaId", Guid.NewGuid().ToString());
            request.AddJsonBody(idea);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Content, Does.Contain("There is no such idea!"));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingIdea()
        {
            var request = new RestRequest("/api/Idea/Delete", Method.Delete);

            request.AddQueryParameter("ideaId", Guid.NewGuid().ToString());

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Content, Does.Contain("There is no such idea!"));
        }






    }
}
