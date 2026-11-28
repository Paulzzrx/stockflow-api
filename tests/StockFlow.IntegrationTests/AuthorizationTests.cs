using System.Net;
using System.Net.Http.Headers;
using StockFlow.Application.Features.Auth;
using StockFlow.Application.Features.Categories;
using StockFlow.Application.Features.Users;
using StockFlow.Application.Features.Warehouses;
using StockFlow.Domain.Users;
using StockFlow.IntegrationTests.Infrastructure;

namespace StockFlow.IntegrationTests;

public class AuthorizationTests(StockFlowApiFactory factory) : IClassFixture<StockFlowApiFactory>
{
    [Fact]
    public async Task Viewer_can_read_but_cannot_write()
    {
        var viewer = await factory.CreateClientForAsync(UserRole.Viewer);

        await (await viewer.GetAsync("/api/v1/categories")).ShouldHaveStatusAsync(HttpStatusCode.OK);
        var response = await viewer.PostJsonAsync("/api/v1/categories", new CategoryRequest("Forbidden", null));

        await response.ReadProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Only_admin_can_create_warehouses()
    {
        var manager = await factory.CreateClientForAsync(UserRole.Manager);
        var admin = await factory.CreateClientForAsync(UserRole.Admin);
        var request = new CreateWarehouseRequest($"W-{Guid.NewGuid():N}"[..12], "Overflow", null);

        await (await manager.PostJsonAsync("/api/v1/warehouses", request)).ShouldHaveStatusAsync(HttpStatusCode.Forbidden);
        await (await admin.PostJsonAsync("/api/v1/warehouses", request)).ShouldHaveStatusAsync(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Admin_can_promote_a_viewer_to_manager()
    {
        var admin = await factory.CreateClientForAsync(UserRole.Admin);
        var anonymous = factory.CreateClient();
        var email = $"promote-{Guid.NewGuid():N}@example.com";
        const string password = "Sample@2026";
        var user = await (await anonymous.PostJsonAsync("/api/v1/auth/register", new RegisterRequest(email, password, "Promoted")))
            .ReadAsync<UserDto>(HttpStatusCode.Created);

        var promoted = await (await admin.PutJsonAsync($"/api/v1/users/{user.Id}/role", new ChangeRoleRequest(UserRole.Manager)))
            .ReadAsync<UserDto>();

        promoted.Role.ShouldBe(UserRole.Manager);
        var auth = await (await anonymous.PostJsonAsync("/api/v1/auth/login", new LoginRequest(email, password))).ReadAsync<AuthResponse>();
        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        await (await anonymous.PostJsonAsync("/api/v1/categories", new CategoryRequest($"Promoted {Guid.NewGuid():N}", null)))
            .ShouldHaveStatusAsync(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Manager_cannot_list_users()
    {
        var manager = await factory.CreateClientForAsync(UserRole.Manager);

        await (await manager.GetAsync("/api/v1/users")).ShouldHaveStatusAsync(HttpStatusCode.Forbidden);
    }
}
