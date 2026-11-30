// The chosen display name is remembered between visits.
import { DISPLAY_NAME_MAX } from "./types";

const KEY = "teamchat.display_name";

export const session = {
  load(): string {
    try {
      return localStorage.getItem(KEY) ?? "";
    } catch {
      return "";
    }
  },
  save(name: string): void {
    try {
      localStorage.setItem(KEY, name);
    } catch {
      /* storage unavailable: the name just isn't remembered */
    }
  }
};

/** Returns an error text, or null when the name is acceptable (1-24 chars after trimming). */
export function validateDisplayName(name: string): string | null {
  const trimmed = name.trim();
  if (!trimmed) return "Enter a display name.";
  if (trimmed.length > DISPLAY_NAME_MAX) return `Use at most ${DISPLAY_NAME_MAX} characters.`;
  return null;
}
