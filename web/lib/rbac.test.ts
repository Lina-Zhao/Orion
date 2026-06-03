import { describe, expect,it } from "vitest";

import { canWrite, WRITE_ROLE } from "./rbac";

describe("canWrite", () => {
  it("allows the ItemsReadWrite role", () => {
    expect(canWrite(WRITE_ROLE)).toBe(true);
  });

  it("denies the read-only role", () => {
    expect(canWrite("ItemsRead")).toBe(false);
  });

  it("denies undefined / null roles", () => {
    expect(canWrite(undefined)).toBe(false);
    expect(canWrite(null)).toBe(false);
  });
});
