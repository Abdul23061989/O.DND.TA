using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace O.DND.TA.PatientManagement.Filters;

public class SetProfileImageUrlFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var httpContext = context.HttpContext;
        var user = httpContext.Session.GetString("User");
        
        if (!string.IsNullOrEmpty(user))
        {
            var profileImageUrl = httpContext.Session.GetString("ProfileImageUrl") ?? "/images/default-profile.svg";
            if (context.Controller is Controller controller)
            {
                controller.ViewBag.ProfileImageUrl = profileImageUrl;
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        // Not needed for this filter
    }
}
