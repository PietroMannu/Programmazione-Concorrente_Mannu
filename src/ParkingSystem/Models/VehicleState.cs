namespace ParkingSystem.Models;

public enum VehicleState
{
    Waiting = 0,
    Entering = 1,
    Parked = 2,
    Exiting = 3,
    Served = 4,
    TimedOut = 5
}