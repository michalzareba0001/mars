using UnityEngine;

namespace MarsColony.Vehicles
{
    /// <summary>Ktoś, kogo łazik transportowy może podwieźć (astronauta, robot).</summary>
    public interface IRidePassenger
    {
        Transform Transform { get; }
        /// <summary>Wsiada: chowa się i przestaje sam chodzić (łazik go wiezie).</summary>
        void BoardRide();
        /// <summary>Wysiada w podanym miejscu i idzie dalej sam.</summary>
        void LeaveRide(Vector3 at);
        /// <summary>Kurs odwołany (np. burza, brak drogi) – idzie pieszo.</summary>
        void RideCancelled();
    }

    /// <summary>Jedna prośba o podwózkę: kto, dokąd, który łazik, czy już siedzi w środku.</summary>
    public class RideRequest
    {
        public IRidePassenger Passenger;
        public Vector3 Destination;
        public TransportRover Rover;
        public bool Aboard;
        public bool Finished;
    }
}
