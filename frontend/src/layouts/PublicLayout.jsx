import { Outlet } from 'react-router-dom'
import Brand from '../components/Brand'
import Navbar from '../components/Navbar'

export default function PublicLayout() {
  return (
    <div className="site">
      <Navbar />
      <main className="site-main">
        <Outlet />
      </main>
      <footer className="footer">
        <div className="container footer-inner">
          <Brand />
          <p>Event management for your organisation. Create events, register, and track attendance.</p>
        </div>
      </footer>
    </div>
  )
}
