import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setListMovieOption, setListMovieOverviewOption } from 'Store/Actions/discoverMovieActions';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import DiscoverMovieOverviewOptionsModalContent from './DiscoverMovieOverviewOptionsModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.discoverMovie,
    selectShowRatings,
    (discoverMovie, showRatings) => {
      return {
        ...discoverMovie.options,
        ...discoverMovie.overviewOptions,
        showRatings
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onChangeOverviewOption(payload) {
      dispatch(setListMovieOverviewOption(payload));
    },
    onChangeOption(payload) {
      dispatch(setListMovieOption(payload));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(DiscoverMovieOverviewOptionsModalContent);
