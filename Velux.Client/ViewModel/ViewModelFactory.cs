using Velux.Client.Model;

namespace Velux.Client.ViewModel;

// Laver en ViewModel til hver side og giver den de Models, den skal bruge.
public class ViewModelFactory(ISupplierModel model, IAdministrationModel administration, IUserSession session)
{
    public LoginViewModel CreateLoginViewModel() => new(session);
    public SupplierDataViewModel CreateSupplierDataViewModel() => new(model);
    public SupplierComparisonViewModel CreateSupplierComparisonViewModel() => new(model);
    public ReviewViewModel CreateReviewViewModel() => new(model);
    public RequirementsViewModel CreateRequirementsViewModel() => new(model, administration);
    public AdministrationViewModel CreateAdministrationViewModel() => new(model, administration);
}
