using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.RadarrList2.IMDbList
{
    public class IMDbSettingsValidator : AbstractValidator<IMDbListSettings>
    {
        public IMDbSettingsValidator()
        {
            RuleFor(c => c.ListId).Cascade(CascadeMode.Stop)
                .NotEmpty()
                .Matches(@"^(top250|popular|ur\d+|p[a-zA-Z0-9]+)$")
                .WithMessage("List ID must be 'top250', 'popular' or an IMDb user watchlist ID starting with 'ur' or 'p'");
        }
    }

    public class IMDbListSettings : ImportListSettingsBase<IMDbListSettings>
    {
        private static readonly IMDbSettingsValidator Validator = new();

        [FieldDefinition(1, Label = "List/User ID", HelpText = "IMDb user ID starting with 'ur' or 'p', 'top250' or 'popular'")]
        public string ListId { get; set; }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
