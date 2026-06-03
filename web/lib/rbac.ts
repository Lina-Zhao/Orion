export const WRITE_ROLE = "ItemsReadWrite";

export function canWrite(role: string | undefined | null): boolean {
  return role === WRITE_ROLE;
}
