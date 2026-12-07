// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using cCoder.Security.Data.EF.Interfaces;
using cCoder.Security.Models.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Web.AcceptanceTests.Infrastructure;
using Xunit;

namespace Web.AcceptanceTests.Tests;

[Collection(WebAcceptanceCollection.Name)]
public sealed partial class TenantCrudTests(WebAcceptanceFixture fixture)
{
    [Fact]
    public async Task PortalAdministratorCanManageTenantThroughCore()
    {
        // Given
        using IServiceScope scope = fixture.Factory.Services.CreateScope();

        using var database = scope.ServiceProvider
            .GetRequiredService<ISecurityDbContextFactory>()
            .CreateDbContext(ignoreAuthInfo: true);

        SSORole role = await database.Roles.IgnoreQueryFilters()
            .SingleAsync(
                predicate: item => item.TenantId == "acceptance" && item.Name == "Acceptance Tenant Admins");

        string privileges = role.Privs;
        bool portalAdmin = role.UsersArePortalAdmins;
        role.Privs += ",tenant_create,tenant_update,tenant_delete";
        role.UsersArePortalAdmins = true;
        await database.SaveChangesAsync();

        using HttpClient client = fixture.CreateMetadataClient();
        const string collection = "/Api/Security/Tenant";
        string id = $"core-crud-{Guid.NewGuid():N}";
        string resource = $"{collection}('{id}')";
        JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };

        try
        {
            // When
            using HttpResponseMessage created = await client.PostAsJsonAsync(
                requestUri: collection,
                value: new { Id = id, Name = "Core CRUD", Description = "Original" },
                options: options);

            // Then
            created.StatusCode.Should()
                .Be(expected: HttpStatusCode.Created, because: await created.Content.ReadAsStringAsync());

            try
            {
                using HttpResponseMessage list = await client.GetAsync(requestUri: $"{collection}?$filter=Id eq '{id}'");

                list.StatusCode.Should()
                    .Be(expected: HttpStatusCode.OK);

                string content = await list.Content.ReadAsStringAsync();

                content.Should()
                    .Contain(expected: id);

                Tenant original = await client.GetFromJsonAsync<Tenant>(requestUri: resource, options: options);

                original.Description.Should()
                    .Be(expected: "Original");

                using HttpResponseMessage updated = await client.PutAsJsonAsync(
                    requestUri: resource,
                    value: new { Id = id, Name = "Core CRUD", Description = "Updated" },
                    options: options);

                updated.StatusCode.Should()
                    .Be(expected: HttpStatusCode.OK, because: await updated.Content.ReadAsStringAsync());

                Tenant persisted = await client.GetFromJsonAsync<Tenant>(requestUri: resource, options: options);

                persisted.Description.Should()
                    .Be(expected: "Updated");
            }
            finally
            {
                using HttpResponseMessage deleted = await client.DeleteAsync(requestUri: resource);

                deleted.StatusCode.Should()
                    .Be(expected: HttpStatusCode.NoContent, because: await deleted.Content.ReadAsStringAsync());
            }

            using HttpResponseMessage missing = await client.GetAsync(requestUri: resource);

            missing.StatusCode.Should()
                .Be(expected: HttpStatusCode.NotFound);
        }
        finally
        {
            role.Privs = privileges;
            role.UsersArePortalAdmins = portalAdmin;
            await database.SaveChangesAsync();
        }
    }
}