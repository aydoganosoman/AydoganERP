/**
 * GİB documents carry Turkish local dates, whatever time zone the browser is in (Turkey has kept UTC+3 all year since 2016).
 * `toISOString()` gives the UTC date, which is the day before between 00:00 and 03:00 in Turkey.
 */
const zone = 'Europe/Istanbul';

function parts(now: Date) {
    const get = (options: Intl.DateTimeFormatOptions) => new Intl.DateTimeFormat('en-CA', { timeZone: zone, hourCycle: 'h23', ...options });
    return {
        date: get({ year: 'numeric', month: '2-digit', day: '2-digit' }).format(now),
        time: get({ hour: '2-digit', minute: '2-digit' }).format(now)
    };
}

/** Today's date in Turkey as yyyy-MM-dd. */
export const todayInTurkey = (now = new Date()) => parts(now).date;

/** The current time in Turkey as HH:mm. */
export const timeInTurkey = (now = new Date()) => parts(now).time;
