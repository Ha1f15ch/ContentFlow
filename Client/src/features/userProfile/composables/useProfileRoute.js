import { useAuthStore } from "@/features/auth/stores/authStore";
import { getProfileRoute } from "@/features/userProfile/utils/profileNavigation";

export function useProfileRoute() {
  const authStore = useAuthStore();

  function profileRoute(profileId) {
    return getProfileRoute(profileId, authStore.user?.id);
  }

  return { profileRoute };
}
