import { apiRequest, useApi } from '../Shared/apiClient'

const path = id => '/api/reviews/part/' + encodeURIComponent(id)

export function useReviews(id) {
  return useApi(path(id))
}

export function saveReview(id, reviewId, input) {
  return apiRequest(reviewId ? path(id) + '/' + reviewId : path(id), {
    method: reviewId ? 'PUT' : 'POST',
    body: JSON.stringify(input),
  })
}

export function deleteReview(id, reviewId) {
  return apiRequest(path(id) + '/' + reviewId, { method: 'DELETE' })
}

export function useReviewInsights(id) {
  return useApi(path(id) + '/insights')
}
