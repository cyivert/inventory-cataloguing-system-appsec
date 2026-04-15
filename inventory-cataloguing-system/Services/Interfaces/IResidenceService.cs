/*
* FILE : IResidenceService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the IResidenceService interface, which declares the contract for the ResidenceService class responsible
*/

using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;

namespace inventory_cataloguing_system.Services.Interfaces
{
    //
    // CLASS : IResidenceService
    // DESCRIPTION : This interface defines the contract for the ResidenceService, which is responsible for handling all business logic related to
    //               residences, including creating, retrieving, updating, and soft deleting residences. The service methods ensure that operations
    //               are performed in the context of the authenticated user to maintain data integrity and security.
    //
    public interface IResidenceService
    {
        // getResidenceByUser will return a list of residences associated with the specified userId.
        Task<List<Residence>> getResidenceByUser(int userId);

        // getResidenceSummaries will return a list of ResidenceSummaryViewModels for all residences owned by the user,
        // each containing the address, room count, total item count, and total estimated value.
        Task<List<ResidenceSummaryViewModel>> getResidenceSummaries(int userId);

        // getResidenceById will return a specific residence based on the provided residenceId and userId. It ensures that the residence belongs to the user.
        Task<Residence?> getResidenceById(int residenceId, int userId);

        // getResidenceSummary will return a ResidenceSummaryViewModel containing detailed information about the residence, including room count, total item count, and total estimated value.
        // It ensures that the residence belongs to the user.
        Task<ResidenceSummaryViewModel?> getResidenceSummary(int residenceId, int userId);

        // createResidence will create a new residence based on the provided ResidenceFormViewModel and associate it with the specified userId. It returns the created Residence object.
        Task<Residence> createResidence(ResidenceFormViewModel model, int userId);

        // updateResidence will update an existing residence based on the provided ResidenceFormViewModel and userId. It ensures that the residence belongs to the user before performing the update.
        // It returns a boolean indicating whether the update was successful.
        Task<bool> updateResidence(ResidenceFormViewModel model, int userId);

        // softDeleteResidence will perform a soft delete on the residence with the specified residenceId and userId. It ensures that the residence belongs to the user before performing the soft delete.
        Task<bool> softDeleteResidence(int residenceId, int userId);
    }
}
