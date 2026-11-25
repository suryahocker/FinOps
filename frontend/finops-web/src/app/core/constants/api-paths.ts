/**
 * Every server path in one place, so a route is never spelled twice in the client. Mirrors
 * ApiRoutes on the server.
 */
export const ApiPaths = {
  auth: {
    login: '/auth/login',
    logout: '/auth/logout',
    me: '/auth/me',
    changePassword: '/auth/change-password',
  },
  users: {
    base: '/users',
    byId: (id: string) => `/users/${id}`,
    activate: (id: string) => `/users/${id}/activate`,
    deactivate: (id: string) => `/users/${id}/deactivate`,
    roles: (id: string) => `/users/${id}/roles`,
    resetPassword: (id: string) => `/users/${id}/reset-password`,
    roleList: '/roles',
  },
  company: '/company',
  fiscal: {
    years: '/fiscal-years',
    yearById: (id: number) => `/fiscal-years/${id}`,
    periodsOfYear: (id: number) => `/fiscal-years/${id}/periods`,
    currentPeriod: '/periods/current',
    closePeriod: (id: number) => `/periods/${id}/close`,
    reopenPeriod: (id: number) => `/periods/${id}/reopen`,
  },
  accounts: {
    base: '/accounts',
    byId: (id: number) => `/accounts/${id}`,
    activate: (id: number) => `/accounts/${id}/activate`,
    deactivate: (id: number) => `/accounts/${id}/deactivate`,
    lookup: '/accounts/lookup',
  },
  journals: {
    base: '/journals',
    byId: (id: number) => `/journals/${id}`,
    submit: (id: number) => `/journals/${id}/submit`,
    approve: (id: number) => `/journals/${id}/approve`,
    reject: (id: number) => `/journals/${id}/reject`,
    post: (id: number) => `/journals/${id}/post`,
    reverse: (id: number) => `/journals/${id}/reverse`,
    audit: (id: number) => `/journals/${id}/audit`,
  },
  approvals: {
    pending: '/approvals/pending',
    count: '/approvals/count',
  },
  generalLedger: {
    base: '/general-ledger',
    transactions: '/general-ledger/transactions',
  },
  reports: {
    trialBalance: '/reports/trial-balance',
    profitAndLoss: '/reports/profit-and-loss',
  },
  dashboard: '/dashboard/summary',
  auditLogs: '/audit-logs',
} as const;
