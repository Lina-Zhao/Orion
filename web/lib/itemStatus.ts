import { canWrite } from "./rbac";

/**
 * Raw status as it can arrive from the API. The server's `ItemStatus` C# enum
 * (Active = 0, Archived = 1) is serialized by System.Text.Json WITHOUT a
 * string-enum converter, so it arrives as the number 0/1. We still accept the
 * string form ("Active"/"Archived") defensively in case a converter is added.
 */
export type RawItemStatus = number | string | null | undefined;

export type ItemStatusLabel = "Active" | "Archived";

/**
 * Normalize a raw status value (number 0/1 OR string "Active"/"Archived",
 * case-insensitive) into a stable label. Unknown / missing values default to
 * "Active".
 */
export function normalizeStatus(raw: RawItemStatus): ItemStatusLabel {
  if (typeof raw === "number") {
    return raw === 1 ? "Archived" : "Active";
  }
  if (typeof raw === "string") {
    const v = raw.trim().toLowerCase();
    if (v === "archived" || v === "1") return "Archived";
    return "Active";
  }
  return "Active";
}

export function isArchived(raw: RawItemStatus): boolean {
  return normalizeStatus(raw) === "Archived";
}

/**
 * Decide whether the Archive action should be shown for a given role and
 * current status. Shown only for a writer acting on a non-archived item.
 */
export function canArchive(
  role: string | undefined | null,
  raw: RawItemStatus
): boolean {
  return canWrite(role) && !isArchived(raw);
}
