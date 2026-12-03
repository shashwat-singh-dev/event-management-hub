import {
  Bell,
  CalendarDays,
  FolderKanban,
  LayoutDashboard,
  PlusCircle,
  ChartColumn,
  ShieldCheck,
  Ticket,
  UserRound,
  Users,
} from 'lucide-react'
import { ROLES } from '../utils/roles'

const profile = { to: '/profile', label: 'My profile', icon: UserRound }

/** Sidebar links for each role. `end` makes the link active only on its exact path. */
export const NAVIGATION = {
  [ROLES.PARTICIPANT]: [
    { to: '/participant', label: 'Overview', icon: LayoutDashboard, end: true },
    { to: '/events', label: 'Browse events', icon: CalendarDays },
    { to: '/participant/bookings', label: 'My bookings', icon: Ticket },
    { to: '/participant/notifications', label: 'Notifications', icon: Bell },
    profile,
  ],
  [ROLES.ORGANISER]: [
    { to: '/organiser', label: 'Overview', icon: LayoutDashboard, end: true },
    { to: '/organiser/events', label: 'My events', icon: CalendarDays, end: true },
    { to: '/organiser/events/new', label: 'Create event', icon: PlusCircle },
    { to: '/organiser/categories', label: 'Categories', icon: FolderKanban },
    { to: '/organiser/reports', label: 'Reports', icon: ChartColumn },
    profile,
  ],
  [ROLES.ADMIN]: [
    { to: '/admin', label: 'Overview', icon: LayoutDashboard, end: true },
    { to: '/admin/users', label: 'Users', icon: Users },
    { to: '/admin/roles', label: 'Roles', icon: ShieldCheck },
    { to: '/admin/events', label: 'All events', icon: CalendarDays },
    { to: '/admin/reports', label: 'Reports', icon: ChartColumn },
    profile,
  ],
}
