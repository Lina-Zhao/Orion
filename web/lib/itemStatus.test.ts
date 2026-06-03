import { describe, expect,it } from "vitest";

import { canArchive,isArchived, normalizeStatus } from "./itemStatus";
import { WRITE_ROLE } from "./rbac";

describe("normalizeStatus", () => {
  it("normalizes numeric inputs", () => {
    expect(normalizeStatus(0)).toBe("Active");
    expect(normalizeStatus(1)).toBe("Archived");
  });

  it("normalizes string inputs (case-insensitive)", () => {
    expect(normalizeStatus("Active")).toBe("Active");
    expect(normalizeStatus("Archived")).toBe("Archived");
    expect(normalizeStatus("archived")).toBe("Archived");
    expect(normalizeStatus("ACTIVE")).toBe("Active");
  });

  it("accepts numeric-string inputs", () => {
    expect(normalizeStatus("1")).toBe("Archived");
    expect(normalizeStatus("0")).toBe("Active");
  });

  it("defaults unknown / missing values to Active", () => {
    expect(normalizeStatus(undefined)).toBe("Active");
    expect(normalizeStatus(null)).toBe("Active");
    expect(normalizeStatus(99)).toBe("Active");
    expect(normalizeStatus("bogus")).toBe("Active");
  });
});

describe("isArchived", () => {
  it("detects archived from number and string", () => {
    expect(isArchived(1)).toBe(true);
    expect(isArchived("Archived")).toBe(true);
    expect(isArchived(0)).toBe(false);
    expect(isArchived("Active")).toBe(false);
  });
});

describe("canArchive", () => {
  it("is shown only for a writer on an active item", () => {
    expect(canArchive(WRITE_ROLE, 0)).toBe(true);
    expect(canArchive(WRITE_ROLE, "Active")).toBe(true);
  });

  it("is hidden for a read-only role", () => {
    expect(canArchive("ItemsRead", 0)).toBe(false);
    expect(canArchive(undefined, 0)).toBe(false);
    expect(canArchive(null, "Active")).toBe(false);
  });

  it("is hidden for already-archived items", () => {
    expect(canArchive(WRITE_ROLE, 1)).toBe(false);
    expect(canArchive(WRITE_ROLE, "Archived")).toBe(false);
  });
});
