import AppState from 'App/State/AppState';

function selectShowRatings(state: AppState) {
  return state.settings.ui.item.showRatings;
}

export default selectShowRatings;
