using Microsoft.AspNetCore.Components;

namespace Velux.Client.View;

// Skifter mellem siderne. Bruges af menuen.
public class ViewHandler(NavigationManager navigation)
{
    public void OpenSupplierData() => navigation.NavigateTo("supplier-data");
    public void OpenSupplierComparison() => navigation.NavigateTo("supplier-comparison");
    public void OpenReview() => navigation.NavigateTo("review");
    public void OpenRequirements() => navigation.NavigateTo("requirements");
    public void OpenAdministration() => navigation.NavigateTo("administration");
}
