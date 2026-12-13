import { useEffect, useState } from 'react'
const UNREACHABLE = 'Nepavyko pasiekti serverio. Patikrinkite, ar jis veikia, ir bandykite dar kartą.'

export async function request(url, method__________, body___________){
    const request = await fetch(url, {
                    method: method__________,
                    headers: { 'Content-Type': 'application/json' },
                    body: body___________})
    
    if(!request.ok){
        const error = new Error(data?.message ?? UNREACHABLE)
        throw error
    }
    const request_text = await request.json()
    return request_text
}