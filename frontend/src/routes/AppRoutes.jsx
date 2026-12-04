import { Route, Routes } from 'react-router-dom'
import DashboardLayout from '../layouts/DashboardLayout'
import PublicLayout from '../layouts/PublicLayout'
import Forbidden from '../pages/public/Forbidden'
import EventDetails from '../pages/public/EventDetails'
import EventList from '../pages/public/EventList'
import Home from '../pages/public/Home'
import Login from '../pages/public/Login'
import NotFound from '../pages/public/NotFound'
import Register from '../pages/public/Register'
import Categories from '../pages/organiser/Categories'
import Participants from '../pages/organiser/Participants'
import Reports from '../pages/organiser/Reports'
import EventForm from '../pages/organiser/EventForm'
import MyEvents from '../pages/organiser/MyEvents'
import MyBookings from '../pages/participant/MyBookings'
import Notifications from '../pages/participant/Notifications'
import Overview from '../pages/participant/Overview'
import ComingSoon from '../pages/shared/ComingSoon'
import DashboardWelcome from '../pages/shared/DashboardWelcome'
import Profile from '../pages/shared/Profile'
import { ROLES } from '../utils/roles'
import GuestRoute from './GuestRoute'
import ProtectedRoute from './ProtectedRoute'

export default function AppRoutes() {
  return (
    <Routes>
      {/* Public pages */}
      <Route element={<PublicLayout />}>
        <Route index element={<Home />} />
        <Route path="events" element={<EventList />} />
        <Route path="events/:id" element={<EventDetails />} />
        <Route element={<GuestRoute />}>
          <Route path="login" element={<Login />} />
          <Route path="register" element={<Register />} />
        </Route>
        <Route path="forbidden" element={<Forbidden />} />
        <Route path="*" element={<NotFound />} />
      </Route>

      {/* Pages that need a login */}
      <Route element={<ProtectedRoute />}>
        <Route element={<DashboardLayout />}>
          <Route path="profile" element={<Profile />} />

          <Route element={<ProtectedRoute roles={[ROLES.PARTICIPANT]} />}>
            <Route path="participant" element={<Overview />} />
            <Route path="participant/bookings" element={<MyBookings />} />
            <Route path="participant/notifications" element={<Notifications />} />
          </Route>

          <Route element={<ProtectedRoute roles={[ROLES.ORGANISER, ROLES.ADMIN]} />}>
            <Route path="organiser" element={<DashboardWelcome />} />
            <Route path="organiser/events" element={<MyEvents />} />
            <Route path="organiser/events/new" element={<EventForm />} />
            <Route path="organiser/events/:id/edit" element={<EventForm />} />
            <Route path="organiser/events/:id/participants" element={<Participants />} />
            <Route path="organiser/categories" element={<Categories />} />
            <Route path="organiser/reports" element={<Reports />} />
          </Route>

          <Route element={<ProtectedRoute roles={[ROLES.ADMIN]} />}>
            <Route path="admin" element={<DashboardWelcome />} />
            <Route path="admin/users" element={<ComingSoon title="Users" stage="F4" />} />
            <Route path="admin/roles" element={<ComingSoon title="Roles" stage="F4" />} />
            <Route path="admin/events" element={<ComingSoon title="All events" stage="F4" />} />
            <Route path="admin/reports" element={<ComingSoon title="Reports" stage="F4" />} />
          </Route>
        </Route>
      </Route>
    </Routes>
  )
}
