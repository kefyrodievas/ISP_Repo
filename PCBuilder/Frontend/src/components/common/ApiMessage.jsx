function ApiMessage({ error, onRetry }) {
  if (!error) {
    return <div className="catalog-empty" role="status">Kraunama...</div>
  }

  return (
    <div className="catalog-error" role="alert">
      <p className="api-message-text">{error.message}</p>
      {error.status !== 404 && (
        <button type="button" className="secondary-button" onClick={onRetry}>
          Bandyti dar kartą
        </button>
      )}
    </div>
  )
}

export default ApiMessage
