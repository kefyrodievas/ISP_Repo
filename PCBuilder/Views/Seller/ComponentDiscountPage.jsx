import { useParams } from 'react-router-dom'
import { useEffect, useState } from 'react'
import { request } from "./fetch"
import "./ComponentEdit.css"

// "2026-12-14T00:00:00" -> "2026-12-14" (what <input type="date"> needs)
const toDateInput = (value) => (value ?? "").slice(0, 10)

async function getPromotions(partId) {
    return request(`/api/discount/part/${partId}`, 'GET', null)
}

function toBody(d) {
    return JSON.stringify({
        StartDate: `${d.start}T00:00:00`,
        EndDate: `${d.end}T00:00:00`,
        Percent: Number(d.percent)
    })
}

async function addPromotion(partId, d) {
    return request(`/api/discount/part/${partId}`, 'POST', toBody(d))
}

async function updatePromotion(promoId, d) {
    return request(`/api/discount/${promoId}`, 'PUT', toBody(d))
}

async function deletePromotion(promoId) {
    return request(`/api/discount/${promoId}`, 'DELETE', null)
}

function ComponentDiscountPage() {
    const { id } = useParams()

    const [part, setPart] = useState(null)
    const [promotions, setPromotions] = useState(null)
    const [loadError, setLoadError] = useState(null)
    const [start, setStart] = useState("")
    const [end, setEnd] = useState("")
    const [percent, setPercent] = useState("")
    const [editingId, setEditingId] = useState(null)
    const [leaving, setLeaving] = useState(new Set())
    const [saving, setSaving] = useState(false)

    useEffect(() => {
        let cancelled = false
        Promise.all([
            request(`/api/component/${id}`, 'GET', null),
            getPromotions(id)
        ])
            .then(([p, list]) => {
                if (cancelled) return
                setPart(p)
                setPromotions(list)
            })
            .catch(err => { if (!cancelled) setLoadError(err) })
        return () => { cancelled = true }
    }, [id])

    if (loadError) return <p>Klaida: {loadError.message}</p>
    if (!part || !promotions) return <p>Kraunama…</p>

    const resetForm = () => {
        setStart("")
        setEnd("")
        setPercent("")
        setEditingId(null)
    }

    const startEdit = (promo) => {
        setEditingId(promo.id)
        setStart(toDateInput(promo.startDate))
        setEnd(toDateInput(promo.endDate))
        setPercent(String(promo.percent))
        window.scrollTo({ top: 0, behavior: "smooth" })
    }

    const validate = () => {
        if (!start || !end) return "Įveskite pradžios ir pabaigos datas"
        if (end < start) return "Pabaigos data negali būti ankstesnė už pradžios datą"
        const p = Number(percent)
        if (!(p >= 0.01 && p <= 100)) return "Nuolaida turi būti nuo 0.01 iki 100 %"
        return null
    }

    async function HandleSave() {
        if (saving) return
        const error = validate()
        if (error) {
            alert(error)
            return
        }
        setSaving(true)
        try {
            const data = { start, end, percent }
            if (editingId == null) {
                await addPromotion(id, { start, end, percent })
            } else {
                await updatePromotion(editingId, { start, end, percent })
            }
            resetForm()
            setPromotions(await getPromotions(id))
        } catch (err) {
            alert(err.message)
        } finally {
            setSaving(false)
        }
    }

    async function HandleDelete(promo) {
        if (!window.confirm("Ištrinti šią akciją?")) return
        try {
            await deletePromotion(promo.id)
            if (editingId === promo.id) resetForm()
            setLeaving((prev) => new Set(prev).add(promo.id))
            setTimeout(() => {
                setPromotions((prev) => prev.filter((p) => p.id !== promo.id))
                setLeaving((prev) => {
                    const next = new Set(prev)
                    next.delete(promo.id)
                    return next
                })
            }, 190)
        } catch (err) {
            alert(err.message)
        }
    }

    const percentNumber = Number(percent)
    const salePreview =
        part.price != null && percentNumber > 0 && percentNumber <= 100
            ? (part.price * (1 - percentNumber / 100)).toFixed(2)
            : null

    return (
        <section className="order-details-page component-edit">
            <div className="page-heading">
                <h1>Akcijos: {part.name}</h1>
            </div>

            <div className="orders-table-container">
                <div className="order-details-empty">
                    <table className="orders-table">
                        <tbody>
                            <tr>
                                <td>Pradžios data</td>
                                <td>
                                    <div className="payment-field" style={{ width: "50%" }}>
                                        <input type="date" value={start} onChange={(e) => setStart(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Pabaigos data</td>
                                <td>
                                    <div className="payment-field" style={{ width: "50%" }}>
                                        <input type="date" value={end} min={start} onChange={(e) => setEnd(e.target.value)} />
                                    </div>
                                </td>
                            </tr>
                            <tr>
                                <td>Nuolaida (%)</td>
                                <td>
                                    <div className="payment-field" style={{ width: "50%" }}>
                                        <input
                                            type="number"
                                            min={0.01}
                                            max={100}
                                            step={0.01}
                                            value={percent}
                                            onChange={(e) => setPercent(e.target.value)}
                                        />
                                    </div>
                                </td>
                            </tr>
                            {part.price != null && (
                                <tr>
                                    <td>Kaina</td>
                                    <td>
                                        {part.price.toFixed(2)} €
                                        {salePreview && <> → <strong>{salePreview} €</strong></>}
                                    </td>
                                </tr>
                            )}
                            <tr>
                                <td>Esamos akcijos</td>
                                <td>
                                    {promotions.length === 0 ? (
                                        <span>Akcijų nėra</span>
                                    ) : (
                                        <ul className="ce-conn-list" style={{ marginTop: 0 }}>
                                            {promotions.map((promo) => (
                                                <li
                                                    key={promo.id}
                                                    className={`ce-conn-item ${leaving.has(promo.id) ? "leaving" : ""}`}
                                                >
                                                    <span>
                                                        {promo.percent}% · {toDateInput(promo.startDate)} – {toDateInput(promo.endDate)}
                                                        {promo.active && <strong> (aktyvi)</strong>}
                                                    </span>
                                                    <span className="ce-conn-actions">
                                                        <button
                                                            type="button"
                                                            className="ce-btn small"
                                                            onClick={() => startEdit(promo)}
                                                        >
                                                            Redaguoti
                                                        </button>
                                                        <button
                                                            type="button"
                                                            className="ce-btn danger"
                                                            onClick={() => HandleDelete(promo)}
                                                        >
                                                            Panaikinti
                                                        </button>
                                                    </span>
                                                </li>
                                            ))}
                                        </ul>
                                    )}
                                </td>
                            </tr>
                        </tbody>
                    </table>

                    <div style={{ marginTop: "45px", marginBottom: "20px" }}>
                        <button className="primary-button" onClick={HandleSave} disabled={saving}>
                            {saving
                                ? "Saugoma…"
                                : editingId == null ? "Pridėti akciją" : "Išsaugoti pakeitimus"}
                        </button>
                        {editingId != null && (
                            <button
                                type="button"
                                className="ce-btn"
                                style={{ marginLeft: "12px" }}
                                onClick={resetForm}
                            >
                                Atšaukti redagavimą
                            </button>
                        )}
                    </div>

                    <div className="order-cancel-actions">
                        <a href={`/components/${id}`} className="secondary-button">Redaguoti komponentą</a>
                        <a href="/components" className="secondary-button">Komponentų sąrašas</a>
                    </div>
                </div>
            </div>
        </section>
    )
}

export default ComponentDiscountPage