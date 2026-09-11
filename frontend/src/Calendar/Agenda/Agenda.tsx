import moment from 'moment';
import React, { useMemo } from 'react';
import { useSelector } from 'react-redux';
import AppState from 'App/State/AppState';
import Movie from 'Movie/Movie';
import AgendaEvent from './AgendaEvent';
import styles from './Agenda.module.css';

interface AgendaMovie extends Movie {
  sortDate: moment.Moment;
}

function Agenda() {
  const { start, end, items, options } = useSelector(
    (state: AppState) => state.calendar
  );
  const { showCinemaRelease, showDigitalRelease, showPhysicalRelease } =
    options;

  const events = useMemo(() => {
    const releases = [
      {
        enabled: showCinemaRelease,
        getDate: ({ inCinemas }: Movie) => inCinemas,
      },
      {
        enabled: showDigitalRelease,
        getDate: ({ digitalRelease }: Movie) => digitalRelease,
      },
      {
        enabled: showPhysicalRelease,
        getDate: ({ physicalRelease }: Movie) => physicalRelease,
      },
    ];

    return items
      .reduce<AgendaMovie[]>((acc, item) => {
        const dates = releases
          .filter(({ enabled }) => enabled)
          .map(({ getDate }) => getDate(item))
          .filter((date): date is NonNullable<typeof date> => Boolean(date))
          .map((date) => moment(date))
          .filter((date) => date.isAfter(start) && date.isBefore(end));

        if (dates.length > 0) {
          acc.push({
            ...item,
            sortDate: moment.min(dates),
          });
        }

        return acc;
      }, [])
      .sort(
        (a, b) =>
          a.sortDate.unix() - b.sortDate.unix() ||
          a.sortTitle.localeCompare(b.sortTitle)
      );
  }, [
    items,
    start,
    end,
    showCinemaRelease,
    showDigitalRelease,
    showPhysicalRelease,
  ]);

  return (
    <div className={styles.agenda}>
      {events.map((item, index) => {
        const momentDate = moment(item.sortDate);
        const showDate =
          index === 0 ||
          !moment(events[index - 1].sortDate).isSame(momentDate, 'day');

        return <AgendaEvent key={item.id} showDate={showDate} {...item} />;
      })}
    </div>
  );
}

export default Agenda;
