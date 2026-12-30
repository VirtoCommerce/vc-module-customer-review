using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using VirtoCommerce.CustomerReviews.Core.Models;
using VirtoCommerce.CustomerReviews.ExperienceApi.Authorization;
using VirtoCommerce.FileExperienceApi.Core.Authorization;
using VirtoCommerce.FileExperienceApi.Core.Models;
using VirtoCommerce.FileExperienceApi.Data.Authorization;
using VirtoCommerce.Platform.Core;
using VirtoCommerce.Platform.Core.Security;
using VirtoCommerce.StoreModule.Core.Services;
using Xunit;
using CustomerReviewsModuleConstants = VirtoCommerce.CustomerReviews.Core.ModuleConstants;
using FilePermissions = VirtoCommerce.FileExperienceApi.Core.ModuleConstants.Security.Permissions;

namespace VirtoCommerce.CustomerReviews.Test;

public class CustomerReviewImageAuthorizationTests
{
    private const string Anonymous = "anonymous";
    private const string Customer = "customer";
    private const string Administrator = "administrator";

    [Theory]
    [InlineData(Anonymous, FilePermissions.Read, true)]
    [InlineData(Customer, FilePermissions.Read, true)]
    [InlineData(Administrator, FilePermissions.Read, true)]
    [InlineData(Anonymous, FilePermissions.Delete, false)]
    [InlineData(Customer, FilePermissions.Delete, false)]
    [InlineData(Administrator, FilePermissions.Delete, true)]
    [InlineData(Anonymous, FilePermissions.Update, false)]
    [InlineData(Customer, FilePermissions.Update, false)]
    [InlineData(Administrator, FilePermissions.Update, true)]
    [InlineData(Customer, "unknown", false)]
    [InlineData(Customer, null, false)]
    public async Task AuthorizeAsync_AttachedImage_DependsOnPermission(string userType, string permission, bool expected)
    {
        var file = CreateFile();
        file.OwnerEntityId = "review";
        file.OwnerEntityType = nameof(CustomerReview);

        var result = await AuthorizeAsync(userType, file, permission);

        Assert.Equal(expected, result.Succeeded);
    }

    [Theory]
    [InlineData(Anonymous, FilePermissions.Read)]
    [InlineData(Anonymous, FilePermissions.Delete)]
    [InlineData(Customer, FilePermissions.Delete)]
    public async Task AuthorizeAsync_NotAttachedImage_Succeeds(string userType, string permission)
    {
        var result = await AuthorizeAsync(userType, CreateFile(), permission);

        Assert.True(result.Succeeded);
    }

    private static async Task<AuthorizationResult> AuthorizeAsync(string userType, File file, string permission)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorizationCore();
        services.AddSingleton<Func<UserManager<ApplicationUser>>>(() => null);
        services.AddSingleton(Mock.Of<IStoreService>());
        services.AddSingleton<IAuthorizationHandler, CustomerReviewAuthorizationHandler>();
        services.AddSingleton<IAuthorizationHandler, FileAuthorizationHandler>();
        services.AddSingleton<IFileAuthorizationRequirementFactory, CustomerReviewImageAuthorizationRequirementFactory>();
        services.AddSingleton<IFileAuthorizationService, FileAuthorizationService>();
        await using var provider = services.BuildServiceProvider();

        return await provider.GetRequiredService<IFileAuthorizationService>().AuthorizeAsync(CreateUser(userType), file, permission);
    }

    private static File CreateFile()
    {
        return new File { Id = "file", Scope = CustomerReviewsModuleConstants.CustomerReviewImagesScope };
    }

    private static ClaimsPrincipal CreateUser(string userType)
    {
        return userType switch
        {
            Anonymous => new ClaimsPrincipal(new ClaimsIdentity()),
            Customer => new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userType)], "Test")),
            Administrator => new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, PlatformConstants.Security.SystemRoles.Administrator)], "Test")),
            _ => throw new ArgumentOutOfRangeException(nameof(userType)),
        };
    }
}
