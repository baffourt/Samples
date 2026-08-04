using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LetterGenerator.Api.Tests
{
    public class TemplatesControllerTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public TemplatesControllerTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task UploadTemplate_InvalidFile_ReturnsBadRequest()
        {
            var client = _factory.CreateClient();

            var content = new MultipartFormDataContent();
            content.Add(new StringContent("Test template"), "Name");
            content.Add(new StringContent("Degree"), "ProgramType");
            var fileContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("not a pdf"));
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
            content.Add(fileContent, "TemplateFile", "malicious.pdf");

            var response = await client.PostAsync("/api/templates/upload", content);

            Assert.False(response.IsSuccessStatusCode);
        }
    }
}
