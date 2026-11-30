
import { BrowserRouter, Routes, Route } from 'react-router-dom'

function Home() {
  return (
    <div>
      <h1>Wipro Event Management System</h1>
      <p>Welcome to our Event Management Platform.</p>
    </div>
  )
}

function Login() {
  return <h1>Login Page</h1>
}

function Events() {
  return <h1>Events Page</h1>
}

function Dashboard() {
  return <h1>Dashboard</h1>
}

function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/login" element={<Login />} />
        <Route path="/events" element={<Events />} />
        <Route path="/dashboard" element={<Dashboard />} />
      </Routes>
    </BrowserRouter>
  )
}

export default App
