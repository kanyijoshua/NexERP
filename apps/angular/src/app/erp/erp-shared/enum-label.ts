import { LocalizationService } from '@abp/ng.core';

/** The localization key of an enum member, e.g. `Erp::Enum:RequisitionType.InternalRequest`. */
export function enumKey(enumType: string, member: string): string {
  return `Erp::Enum:${enumType}.${member}`;
}

/**
 * The text of an enum member the server named (`InternalRequest`): its translation when the enum's
 * type is known and translated, otherwise the member name itself, never a raw key.
 */
export function enumMemberLabel(
  localization: LocalizationService,
  enumType: string | null | undefined,
  member: string | null | undefined,
): string {
  if (!member) {
    return '';
  }
  if (!enumType) {
    return member;
  }
  const key = enumKey(enumType, member);
  const text = localization.instant(key);
  // A key with no translation comes back as itself, with or without its resource name.
  return !text || text === key || text === key.substring('Erp::'.length) ? member : text;
}
