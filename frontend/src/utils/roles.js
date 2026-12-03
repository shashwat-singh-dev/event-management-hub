export const ROLES = {
  ADMIN: 'SuperAdmin',
  ORGANISER: 'Organiser',
  PARTICIPANT: 'Participant',
}

export const ROLE_LABELS = {
  SuperAdmin: 'Super Admin',
  Organiser: 'Event Organiser',
  Participant: 'Participant',
}

const PRIORITY = [ROLES.ADMIN, ROLES.ORGANISER, ROLES.PARTICIPANT]

/** The role that decides which dashboard a user sees (each user has one role). */
export function primaryRole(roles = []) {
  return PRIORITY.find((role) => roles.includes(role)) ?? null
}

export function homePathFor(roles = []) {
  switch (primaryRole(roles)) {
    case ROLES.ADMIN:
      return '/admin'
    case ROLES.ORGANISER:
      return '/organiser'
    case ROLES.PARTICIPANT:
      return '/participant'
    default:
      return '/'
  }
}

/**
 * Convenience check used after login to decide whether we may send the user back to the page
 * they were trying to open. The server still enforces every permission; this only avoids
 * sending someone to a page that would show "access denied".
 */
export function canVisit(pathname, roles = []) {
  if (pathname.startsWith('/admin')) return roles.includes(ROLES.ADMIN)
  if (pathname.startsWith('/organiser')) {
    return roles.includes(ROLES.ORGANISER) || roles.includes(ROLES.ADMIN)
  }
  if (pathname.startsWith('/participant')) return roles.includes(ROLES.PARTICIPANT)
  return true
}
