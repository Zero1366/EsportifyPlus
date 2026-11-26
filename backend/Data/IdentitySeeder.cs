
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Esportify.Api.Data;

/// <summary>Initialise les rôles Identity utilisés par le projet.</summary>
public static class IdentitySeeder
{
    /// <summary>Opération : InitializeAsync (IdentitySeeder).</summary>
    /// <param name="services">Paramètre services de type IServiceProvider.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetRequiredService, RoleExistsAsync, CreateAsync, Join, Select.</remarks>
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
