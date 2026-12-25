import { useSelector } from 'react-redux';
import selectShowRatings from 'Store/Selectors/selectShowRatings';

function useShowRatings() {
  return useSelector(selectShowRatings);
}

export default useShowRatings;
