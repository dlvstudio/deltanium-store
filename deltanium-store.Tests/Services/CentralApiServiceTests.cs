using FluentAssertions;
using Xunit;
using DeltaniumStore.Services;
using deltanium_store.Tests.Helpers;
using Moq;
using Moq.Protected;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace deltanium_store.Tests.Services
{
    public class CentralApiServiceTests
    {
        private readonly Mock<HttpMessageHandler> _mockHttpHandler;
        private readonly HttpClient _httpClient;
        private readonly Mock<Microsoft.Extensions.Configuration.IConfiguration> _mockConfig;
        private readonly Mock<Microsoft.Extensions.Configuration.IConfigurationSection> _mockConfigSection;
        private readonly CentralApiService _service;
        private readonly NBitcoin.Key _nodeKey = new NBitcoin.Key();

        public CentralApiServiceTests()
        {
            _mockHttpHandler = new Mock<HttpMessageHandler>();
            _httpClient = new HttpClient(_mockHttpHandler.Object);
            _mockConfig = new Mock<Microsoft.Extensions.Configuration.IConfiguration>();
            _mockConfigSection = new Mock<Microsoft.Extensions.Configuration.IConfigurationSection>();
            
            // Setup default configuration
            _mockConfig.Setup(c => c["CentralApi:BaseUrl"]).Returns("http://localhost:5002");
            _mockConfig.Setup(c => c["Blockchain:BlockerApi"]).Returns("http://localhost:5003");
            _mockConfigSection.Setup(c => c.Value).Returns("30");
            _mockConfig.Setup(c => c.GetSection("CentralApi:Timeout")).Returns(_mockConfigSection.Object);
            
            _service = new CentralApiService(_httpClient, _mockConfig.Object, () => _nodeKey);
        }

        [Fact]
        public async Task GetFollowingUsersAsync_ShouldReturnListOfFollowingUsers()
        {
            // Arrange
            var userPubKey = TestDataBuilder.CreateCompressedPublicKey();
            var followingUsers = new[]
            {
                new { publicKey = TestDataBuilder.CreateCompressedPublicKey() },
                new { publicKey = TestDataBuilder.CreateCompressedPublicKey() }
            };
            
            // Follows are on chain: the Blocker answers GET /api/social/following/{key} with an array.
            var responseJson = JsonSerializer.Serialize(followingUsers);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson, System.Text.Encoding.UTF8, "application/json")
            };

            _mockHttpHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => 
                        req.RequestUri.ToString().StartsWith("http://localhost:5003/api/social/following/")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);

            // Act
            var result = await _service.GetFollowingUsersAsync(userPubKey);

            // Assert
            result.Should().HaveCount(2);
            result.Should().Contain(followingUsers[0].publicKey);
            result.Should().Contain(followingUsers[1].publicKey);
        }

        [Fact]
        public async Task GetFollowingUsersAsync_EmptyResponse_ShouldReturnEmptyList()
        {
            // Arrange
            var userPubKey = TestDataBuilder.CreateCompressedPublicKey();
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
            };

            _mockHttpHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);

            // Act
            var result = await _service.GetFollowingUsersAsync(userPubKey);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetFollowingUsersAsync_ApiError_ShouldReturnEmptyList()
        {
            // Arrange
            var userPubKey = TestDataBuilder.CreateCompressedPublicKey();
            var response = new HttpResponseMessage(HttpStatusCode.InternalServerError);

            _mockHttpHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);

            // Act
            var result = await _service.GetFollowingUsersAsync(userPubKey);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetFollowingUsersAsync_Exception_ShouldReturnEmptyList()
        {
            // Arrange
            var userPubKey = TestDataBuilder.CreateCompressedPublicKey();

            _mockHttpHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new HttpRequestException("Network error"));

            // Act
            var result = await _service.GetFollowingUsersAsync(userPubKey);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetUserInfoAsync_ShouldReturnUserInfoDictionary()
        {
            // Arrange
            var userPubKey = TestDataBuilder.CreateCompressedPublicKey();
            // Profiles are on chain: the Blocker's GET /api/social/profile/{key} (name, bio, avatar; no e-mail exists).
            var userInfo = new Dictionary<string, object>
            {
                { "publicKey", userPubKey },
                { "name", "Test User" },
                { "avatar", "file-1" },
                { "hasProfile", true }
            };
            
            var responseJson = JsonSerializer.Serialize(userInfo);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson, System.Text.Encoding.UTF8, "application/json")
            };

            _mockHttpHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.Is<HttpRequestMessage>(req => 
                        req.RequestUri.ToString().StartsWith("http://localhost:5003/api/social/profile/")),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);

            // Act
            var result = await _service.GetUserInfoAsync(userPubKey);

            // Assert
            result.Should().NotBeEmpty();
            result.Should().ContainKey("publicKey");
            result["fullName"].Should().Be("Test User");     // the names the feed reads
            result["avatarUrl"].Should().Be("file-1");
            result.Should().NotContainKey("email");
        }

        [Fact]
        public async Task GetUserInfoAsync_ApiError_ShouldReturnEmptyDictionary()
        {
            // Arrange
            var userPubKey = TestDataBuilder.CreateCompressedPublicKey();
            var response = new HttpResponseMessage(HttpStatusCode.NotFound);

            _mockHttpHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);

            // Act
            var result = await _service.GetUserInfoAsync(userPubKey);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task GetUserInfoAsync_Exception_ShouldReturnEmptyDictionary()
        {
            // Arrange
            var userPubKey = TestDataBuilder.CreateCompressedPublicKey();

            _mockHttpHandler
                .Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new HttpRequestException("Network error"));

            // Act
            var result = await _service.GetUserInfoAsync(userPubKey);

            // Assert
            result.Should().BeEmpty();
        }






    }
}
