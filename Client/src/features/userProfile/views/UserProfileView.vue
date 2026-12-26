<template>
  <div class="profile-page">
    <div v-if="loading" class="profile-state">
      Загрузка профиля...
    </div>

    <div v-else-if="error" class="profile-state error">
      {{ error }}
    </div>

    <section v-else-if="profile" class="profile-card">
      <ProfileHeader
        :profile="profile"
        :avatar-url="resolvedAvatarUrl"
      >
        <template #actions>
          <button
            class="action-btn"
            :class="{ primary: !isSubscribed, secondary: isSubscribed }"
            type="button"
            :disabled="subscriptionSaving"
            @click="toggleSubscription"
          >
            {{ subscriptionButtonText }}
          </button>
        </template>

        <template #below>
          <p v-if="subscriptionError" class="subscription-error">
            {{ subscriptionError }}
          </p>
        </template>
      </ProfileHeader>

      <ProfileInfoGrid :profile="profile" />

      <ProfileFollowingPanel
        :following="following"
        :loading="followingLoading"
      />
    </section>
  </div>
</template>

<script setup>
import { computed, onMounted, ref, watch } from "vue";
import { useRoute, useRouter } from "vue-router";
import { useAuthStore } from "@/features/auth/stores/authStore";
import { userProfileService } from "@/features/userProfile/api/userProfileService";
import { subscriptionService } from "@/features/userProfile/api/subscriptionService";
import { resolveAvatarUrl } from "@/features/userProfile/utils/subscriptionList";
import ProfileHeader from "@/features/userProfile/components/ProfileHeader.vue";
import ProfileInfoGrid from "@/features/userProfile/components/ProfileInfoGrid.vue";
import ProfileFollowingPanel from "@/features/userProfile/components/ProfileFollowingPanel.vue";

const route = useRoute();
const router = useRouter();
const authStore = useAuthStore();

const loading = ref(true);
const followingLoading = ref(false);
const error = ref("");
const profile = ref(null);
const following = ref([]);
const subscriptionSaving = ref(false);
const subscriptionError = ref("");

const profileId = computed(() => {
  const id = Number(route.params.profileId);
  return Number.isNaN(id) ? null : id;
});

const resolvedAvatarUrl = computed(() => resolveAvatarUrl(profile.value?.avatarUrl));

const isSubscribed = computed(() => profile.value?.subscriptionInfo?.isActive === true);

const subscriptionButtonText = computed(() => {
  if (subscriptionSaving.value) {
    return isSubscribed.value ? "Отписываемся..." : "Подписываемся...";
  }

  return isSubscribed.value ? "Отписаться" : "Подписаться";
});

async function loadProfile() {
  if (!authStore.isAuthenticated) {
    await router.replace("/login");
    return;
  }

  if (!profileId.value) {
    error.value = "Некорректный идентификатор профиля.";
    loading.value = false;
    return;
  }

  loading.value = true;
  followingLoading.value = true;
  error.value = "";
  subscriptionError.value = "";
  following.value = [];

  try {
    await authStore.bootstrap();

    if (authStore.user?.id === profileId.value) {
      await router.replace({ name: "myProfile" });
      return;
    }

    const profileResponse = await userProfileService.getById(profileId.value);
    profile.value = profileResponse.data;

    try {
      const followingResponse = await userProfileService.getFollowing(profileId.value);
      following.value = Array.isArray(followingResponse.data) ? followingResponse.data : [];
    } catch (followingErr) {
      console.error("Ошибка загрузки подписок:", followingErr);
      following.value = [];
    }
  } catch (err) {
    console.error("Ошибка загрузки профиля:", err);
    error.value = err?.response?.data?.message || "Не удалось загрузить профиль.";
  } finally {
    loading.value = false;
    followingLoading.value = false;
  }
}

async function toggleSubscription() {
  if (!profile.value || subscriptionSaving.value) return;

  subscriptionSaving.value = true;
  subscriptionError.value = "";

  try {
    if (isSubscribed.value) {
      await subscriptionService.unsubscribe(profile.value.id);
      profile.value = {
        ...profile.value,
        subscriptionInfo: null,
      };
      return;
    }

    await subscriptionService.subscribe(profile.value.id);
    profile.value = {
      ...profile.value,
      subscriptionInfo: {
        isActive: true,
        isPaused: false,
        notificationsEnabled: true,
        subscribedAt: new Date().toISOString(),
      },
    };
  } catch (err) {
    console.error("Ошибка изменения подписки:", err);
    subscriptionError.value =
      err?.response?.data?.message || "Не удалось изменить подписку.";
  } finally {
    subscriptionSaving.value = false;
  }
}

onMounted(loadProfile);

watch(
  () => route.params.profileId,
  () => {
    loadProfile();
  }
);
</script>

<style scoped>
.profile-page {
  max-width: 980px;
  margin: 0 auto;
  padding: 24px;
}

.profile-state {
  text-align: center;
  padding: 32px;
  font-size: 18px;
}

.profile-state.error,
.subscription-error {
  color: #d93025;
}

.profile-card {
  background: var(--card-bg, #1f1f1f);
  border: 1px solid var(--border-color, #333);
  border-radius: 16px;
  padding: 24px;
}

.action-btn {
  border: 1px solid var(--border-color);
  background: transparent;
  color: var(--text-primary);
  border-radius: 10px;
  padding: 10px 14px;
  cursor: pointer;
  font: inherit;
  white-space: nowrap;
}

.action-btn.primary {
  background: var(--btn-primary-bg);
  border-color: var(--btn-primary-bg);
  color: white;
}

.action-btn.secondary {
  background: transparent;
}

.action-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}
</style>
