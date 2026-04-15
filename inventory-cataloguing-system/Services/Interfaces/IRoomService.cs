/*
* FILE : IRoomService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the IRoomService interface, which declares the contract for the RoomService class responsible
*/

using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;

namespace inventory_cataloguing_system.Services.Interfaces
{
    //
    // CLASS : IRoomService
    // DESCRIPTION : 
    //
    public interface IRoomService
    {
        // getRoomByResidence will return a list of rooms associated with the specified residenceId and userId.
        Task<List<Room>> getRoomByResidence(int residenceId, int userId);

        // getRoomById will return a single room based on the provided roomId and userId. If the room does not exist or is not associated with the user, it will return null.
        Task<Room?> getRoomById(int roomId, int userId);

        // createRoom will create a new room based on the provided RoomFormViewModel and associate it with the specified userId. It will return the created Room object.
        Task<Room> createRoom(RoomFormViewModel model, int userId);

        // updateRoom will update an existing room based on the provided RoomFormViewModel and userId. It will return true if the update was successful, or false if the room does not exist or is not associated with the user.
        Task<bool> updateRoom(RoomFormViewModel model, int userId);

        // softDeleteRoom will perform a soft delete on the specified roomId for the given userId. It will return true if the soft delete was successful, or false if the room does not exist or is not associated with the user.
        Task<bool> softDeleteRoom(int roomId, int userId);
    }
}
