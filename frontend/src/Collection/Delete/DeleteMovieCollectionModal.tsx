import React from 'react';
import Modal from 'Components/Modal/Modal';
import DeleteMovieCollectionModalContent, {
  DeleteMovieCollectionModalContentProps,
} from './DeleteMovieCollectionModalContent';

interface DeleteMovieCollectionModalProps
  extends DeleteMovieCollectionModalContentProps {
  isOpen: boolean;
}

function DeleteMovieCollectionModal({
  isOpen,
  onModalClose,
  ...otherProps
}: DeleteMovieCollectionModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <DeleteMovieCollectionModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default DeleteMovieCollectionModal;
