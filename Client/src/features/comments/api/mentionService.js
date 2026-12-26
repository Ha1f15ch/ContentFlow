import apiClient from "@/shared/api/HttpClient.js";

export const mentionService = {
  search(postId, query, limit = 8) {
    return apiClient.get("/users/mentions", {
      params: { postId, query, limit },
    });
  },
};
