import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setListMovieOption, setListMoviePosterOption } from 'Store/Actions/discoverMovieActions';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import DiscoverMoviePosterOptionsModalContent from './DiscoverMoviePosterOptionsModalContent';

function createMapStateToProps() {
  return createSelector(
    (state) => state.discoverMovie,
    selectShowRatings,
    (discoverMovie, showRatings) => {
      return {
        ...discoverMovie.options,
        ...discoverMovie.posterOptions,
        showRatings
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onChangePosterOption(payload) {
      dispatch(setListMoviePosterOption(payload));
    },
    onChangeOption(payload) {
      dispatch(setListMovieOption(payload));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(DiscoverMoviePosterOptionsModalContent);
