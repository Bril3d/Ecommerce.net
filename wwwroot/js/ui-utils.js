import { clsx } from "clsx";
import { twMerge } from "tailwind-merge";

/**
 * Utility to merge tailwind classes safely with clsx.
 * Usage: cn('base-class', condition && 'conditional-class', 'another-class')
 */
export function cn(...inputs) {
  return twMerge(clsx(inputs));
}

// Attach to window for global access in scripts if needed
window.cn = cn;
