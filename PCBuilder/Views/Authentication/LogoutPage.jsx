// Atsijungimo patvirtinimo langas: shown when the buyer still has unpaid orders.
function LogoutConfirmModal({ unpaidOrders, isBusy, onConfirm, onCancel }) {
  return (
    <div className="modal-overlay">
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="logout-title">
        <h2 id="logout-title">Turite neapmokėtų užsakymų</h2>
        <p>
          Neapmokėtų užsakymų: {unpaidOrders}. Juos galėsite apmokėti vėl prisijungę.
          Ar tikrai norite atsijungti?
        </p>
        <div className="modal-actions">
          <button type="button" className="secondary-button" onClick={onCancel} disabled={isBusy}>
            Atšaukti
          </button>
          <button type="button" className="danger-button" onClick={onConfirm} disabled={isBusy}>
            Atsijungti
          </button>
        </div>
      </div>
    </div>
  )
}

export default LogoutConfirmModal
