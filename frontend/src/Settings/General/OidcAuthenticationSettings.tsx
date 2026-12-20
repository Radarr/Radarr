import React from 'react';
import FormGroup from 'Components/Form/FormGroup';
import FormInputGroup from 'Components/Form/FormInputGroup';
import FormLabel from 'Components/Form/FormLabel';
import { inputTypes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import { PendingSection } from 'typings/pending';
import General from 'typings/Settings/General';
import translate from 'Utilities/String/translate';

interface OidcAuthenticationSettingsProps {
  oidcAuthority: PendingSection<General>['oidcAuthority'];
  oidcClientId: PendingSection<General>['oidcClientId'];
  oidcClientSecret: PendingSection<General>['oidcClientSecret'];
  oidcUserIdentifier: PendingSection<General>['oidcUserIdentifier'];
  oidcScopes: PendingSection<General>['oidcScopes'];
  oidcProviderName: PendingSection<General>['oidcProviderName'];
  showValidationWarnings?: boolean;
  onInputChange: (change: InputChanged) => void;
}

function OidcAuthenticationSettings({
  oidcAuthority,
  oidcClientId,
  oidcClientSecret,
  oidcUserIdentifier,
  oidcScopes,
  oidcProviderName,
  showValidationWarnings = false,
  onInputChange,
}: OidcAuthenticationSettingsProps) {
  return (
    <>
      <FormGroup>
        <FormLabel>{translate('OidcAuthority')}</FormLabel>

        <FormInputGroup
          type={inputTypes.TEXT}
          name="oidcAuthority"
          helpText={translate('OidcAuthorityHelpText')}
          helpTextWarning={
            showValidationWarnings && !oidcAuthority?.value
              ? translate('AuthenticationRequiredOidcAuthorityHelpTextWarning')
              : undefined
          }
          onChange={onInputChange}
          {...oidcAuthority}
        />
      </FormGroup>

      <FormGroup>
        <FormLabel>{translate('OidcClientId')}</FormLabel>

        <FormInputGroup
          type={inputTypes.TEXT}
          name="oidcClientId"
          helpText={translate('OidcClientIdHelpText')}
          helpTextWarning={
            showValidationWarnings && !oidcClientId?.value
              ? translate('AuthenticationRequiredOidcClientIdHelpTextWarning')
              : undefined
          }
          onChange={onInputChange}
          {...oidcClientId}
        />
      </FormGroup>

      <FormGroup>
        <FormLabel>{translate('OidcClientSecret')}</FormLabel>

        <FormInputGroup
          type={inputTypes.PASSWORD}
          name="oidcClientSecret"
          helpText={translate('OidcClientSecretHelpText')}
          helpTextWarning={
            showValidationWarnings && !oidcClientSecret?.value
              ? translate(
                  'AuthenticationRequiredOidcClientSecretHelpTextWarning'
                )
              : undefined
          }
          onChange={onInputChange}
          {...oidcClientSecret}
        />
      </FormGroup>

      <FormGroup>
        <FormLabel>{translate('OidcUserIdentifier')}</FormLabel>

        <FormInputGroup
          type={inputTypes.TEXT}
          name="oidcUserIdentifier"
          helpText={translate('OidcUserIdentifierHelpText')}
          helpTextWarning={
            showValidationWarnings && !oidcUserIdentifier?.value
              ? translate(
                  'AuthenticationRequiredOidcUserIdentifierHelpTextWarning'
                )
              : undefined
          }
          onChange={onInputChange}
          {...oidcUserIdentifier}
        />
      </FormGroup>

      <FormGroup>
        <FormLabel>{translate('OidcScopes')}</FormLabel>

        <FormInputGroup
          type={inputTypes.TEXT}
          name="oidcScopes"
          helpText={translate('OidcScopesHelpText')}
          onChange={onInputChange}
          {...oidcScopes}
        />
      </FormGroup>

      <FormGroup>
        <FormLabel>{translate('OidcProviderName')}</FormLabel>
        <FormInputGroup
          type={inputTypes.TEXT}
          name="oidcProviderName"
          helpText={translate('OidcProviderNameHelpText')}
          onChange={onInputChange}
          {...oidcProviderName}
        />
      </FormGroup>
    </>
  );
}

export default OidcAuthenticationSettings;
