# Accessibility Notes

## AutomationId Naming

- Use stable, screen-prefixed IDs: `Settings_ThemePicker`, `Main_KeyPlus`, `Units_FromPicker`.
- Prefer the user-visible role or action over layout terms.
- Do not include translated text in `AutomationId`; localization belongs in resources and semantic descriptions.
- Every interactive control touched by a milestone should define both `AutomationId` and `SemanticProperties.Description`.
