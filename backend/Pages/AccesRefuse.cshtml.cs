using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

public class AccesRefuseModel : PageModel
{
    public void OnGet()
    {
        Response.StatusCode = 403;
    }
}