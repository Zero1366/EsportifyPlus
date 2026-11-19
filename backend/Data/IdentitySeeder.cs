
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Esportify.Api.Data;

public static class IdentitySeeder
{
    public static async Task InitializeAsync(
        IServiceProvider services)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();

        string[] roleNames = ["Player", "Admin"];

        foreach (var name in roleNames)
        {
            if (await roles.RoleExistsAsync(name))
            {
                continue;
            }

            var result = await roles.CreateAsync(
                new IdentityRole(name));

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    result.Errors.Select(error => error.Code));

                throw new InvalidOperationException(
                    $"Impossible de créer le rôle '{name}'. " +
                    $"Erreurs Identity : {errors}");
            }
        }
    }
}
