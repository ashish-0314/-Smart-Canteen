export default function getApiError(error, fallback = 'Something went wrong. Please try again.') {
  const problem = error?.response?.data
  if (problem?.errors) return Object.values(problem.errors).flat()[0] || fallback
  return problem?.detail || problem?.title || fallback
}
