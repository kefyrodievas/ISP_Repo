export default function DeletePopup({deleteId, handleCancel, handleDelete}) {
    return (<div className="modal-overlay">
                <div className="modal" role="dialog" aria-modal="true" aria-labelledby="logout-title">
                    <h2 id="logout-title">Ar tikrai norite ištrinti komplektaciją? (id: {deleteId})</h2>
                    <div className="modal-actions">
                        <button type="button" className="secondary-button" onClick={handleCancel}>
                            Atšaukti
                        </button>
                        <button type="button" className="danger-button" onClick={handleDelete}>
                            Ištrinti
                        </button>
                    </div>
                </div>
            </div>);
}