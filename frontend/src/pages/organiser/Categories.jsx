import { useState } from 'react'
import { FolderKanban, PlusCircle } from 'lucide-react'
import Alert from '../../components/ui/Alert'
import Button from '../../components/ui/Button'
import ConfirmDialog from '../../components/ui/ConfirmDialog'
import EmptyState from '../../components/ui/EmptyState'
import { TextAreaField, TextField } from '../../components/ui/FormFields'
import Modal from '../../components/ui/Modal'
import { PageLoader } from '../../components/ui/Spinner'
import { useToast } from '../../context/useToast'
import { useApi } from '../../hooks/useApi'
import { getErrorMessage, getFieldErrors } from '../../services/apiClient'
import { categoryService } from '../../services/categoryService'

function CategoryDialog({ category, onClose, onSaved }) {
  const toast = useToast()
  const [name, setName] = useState(category?.name ?? '')
  const [description, setDescription] = useState(category?.description ?? '')
  const [errors, setErrors] = useState({})
  const [formError, setFormError] = useState('')
  const [saving, setSaving] = useState(false)

  const save = async (event) => {
    event.preventDefault()
    setFormError('')
    const found = {}
    const trimmed = name.trim()
    if (trimmed.length < 2) found.name = 'Enter a name of at least 2 characters.'
    if (trimmed.length > 100) found.name = 'The name can be at most 100 characters.'
    if (description.length > 500) found.description = 'The description can be at most 500 characters.'
    setErrors(found)
    if (Object.keys(found).length > 0) return

    setSaving(true)
    const payload = { name: trimmed, description: description.trim() || null }
    try {
      if (category) await categoryService.update(category.id, payload)
      else await categoryService.create(payload)
      toast.success(category ? 'Category updated.' : 'Category created.')
      onSaved()
    } catch (error) {
      const fieldErrors = getFieldErrors(error)
      setErrors(fieldErrors)
      setFormError(Object.keys(fieldErrors).length > 0 ? '' : getErrorMessage(error))
      setSaving(false)
    }
  }

  return (
    <Modal
      open
      title={category ? 'Edit category' : 'New category'}
      onClose={saving ? () => {} : onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={saving}>
            Cancel
          </Button>
          <Button type="submit" form="category-form" loading={saving}>
            {category ? 'Save changes' : 'Create category'}
          </Button>
        </>
      }
    >
      <form id="category-form" noValidate onSubmit={save}>
        {formError && <Alert tone="error">{formError}</Alert>}
        <TextField label="Name" value={name} onChange={(e) => setName(e.target.value)} error={errors.name} maxLength={100} autoFocus />
        <TextAreaField label="Description" rows={3} value={description} onChange={(e) => setDescription(e.target.value)} error={errors.description} hint="Optional." />
      </form>
    </Modal>
  )
}

export default function Categories() {
  const toast = useToast()
  const categories = useApi(categoryService.list)
  const [editing, setEditing] = useState(null) // null = closed, {} = new, category = edit
  const [toDelete, setToDelete] = useState(null)
  const [deleting, setDeleting] = useState(false)

  const remove = async () => {
    setDeleting(true)
    try {
      await categoryService.remove(toDelete.id)
      toast.success('Category deleted.')
    } catch (error) {
      toast.error(getErrorMessage(error))
    } finally {
      setDeleting(false)
      setToDelete(null)
      categories.reload()
    }
  }

  return (
    <div className="page">
      <div className="row-between page-head">
        <div>
          <h1 className="page-title">Categories</h1>
          <p className="muted">Group events so participants can find them.</p>
        </div>
        <Button onClick={() => setEditing({})}>
          <PlusCircle size={18} /> New category
        </Button>
      </div>

      {categories.error && <Alert tone="error">{getErrorMessage(categories.error, 'Could not load categories.')}</Alert>}
      {categories.loading && !categories.data && <PageLoader label="Loading categories..." />}

      {categories.data &&
        (categories.data.length === 0 ? (
          <div className="card">
            <EmptyState icon={FolderKanban} title="No categories yet" message="Create a category before you create events." action={<Button onClick={() => setEditing({})}>New category</Button>} />
          </div>
        ) : (
          <div className={`table-wrap ${categories.loading ? 'is-refreshing' : ''}`}>
            <table>
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Description</th>
                  <th>Published events</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {categories.data.map((category) => (
                  <tr key={category.id}>
                    <td>
                      <strong>{category.name}</strong>
                    </td>
                    <td>{category.description || <span className="muted">-</span>}</td>
                    <td>{category.eventCount}</td>
                    <td>
                      <div className="action-row">
                        <Button size="sm" variant="secondary" onClick={() => setEditing(category)}>
                          Edit
                        </Button>
                        <Button size="sm" variant="secondary" onClick={() => setToDelete(category)}>
                          Delete
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ))}

      {editing && (
        <CategoryDialog
          key={editing.id ?? 'new'}
          category={editing.id ? editing : null}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null)
            categories.reload()
          }}
        />
      )}

      <ConfirmDialog
        open={Boolean(toDelete)}
        title="Delete this category?"
        message={toDelete ? `"${toDelete.name}" will be removed. A category that still has events cannot be deleted.` : ''}
        confirmLabel="Delete"
        loading={deleting}
        onConfirm={remove}
        onCancel={() => setToDelete(null)}
      />
    </div>
  )
}
