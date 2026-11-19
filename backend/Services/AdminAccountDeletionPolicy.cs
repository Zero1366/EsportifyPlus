namespace Esportify.Api.Services;

public static class AdminAccountDeletionPolicy
{
    public static bool CanDeleteAdmin(int currentAdminCount)
    {
        return currentAdminCount > 1;
    }
}