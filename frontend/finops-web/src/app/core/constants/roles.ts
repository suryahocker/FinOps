/** The four approved MVP roles (decision A-3). Mirrors ApplicationRoles on the server. */
export const Roles = {
  admin: 'Admin',
  controller: 'Controller',
  accountant: 'Accountant',
  viewer: 'Viewer',
} as const;

export type RoleName = (typeof Roles)[keyof typeof Roles];

/** Roles allowed to record transactions. */
export const dataEntryRoles: RoleName[] = [Roles.controller, Roles.accountant];

/** Roles allowed to approve, post, reverse and close periods. */
export const approvalRoles: RoleName[] = [Roles.controller];

export const allRoles: RoleName[] = [Roles.admin, Roles.controller, Roles.accountant, Roles.viewer];
