export default interface UiSettings {
  theme: 'auto' | 'dark' | 'light';
  showRelativeDates: boolean;
  showRatings: boolean;
  shortDateFormat: string;
  longDateFormat: string;
  timeFormat: string;
  firstDayOfWeek: number;
  enableColorImpairedMode: boolean;
  calendarWeekColumnHeader: string;
  movieRuntimeFormat: string;
  movieInfoLanguage: number;
  uiLanguage: number;
}
