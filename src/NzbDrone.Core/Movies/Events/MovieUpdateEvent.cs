using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Movies.Events
{
    public class MovieUpdatedEvent : IEvent
    {
        public Movie Movie { get; private set; }

        public bool PosterChanged { get; }

        public MovieUpdatedEvent(Movie movie, bool posterChanged = false)
        {
            Movie = movie;
            PosterChanged = posterChanged;
        }
    }
}
