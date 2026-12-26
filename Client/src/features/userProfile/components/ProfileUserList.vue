<template>
  <div class="profile-user-list">
    <div v-if="loading" class="list-state">
      Загрузка...
    </div>

    <div v-else-if="!items.length" class="list-state">
      {{ emptyText }}
    </div>

    <div v-else class="list-rows">
      <RouterLink
        v-for="item in items"
        :key="item.key"
        class="profile-row"
        :to="profileRoute(item.profileId)"
      >
        <img
          v-if="item.avatarUrl"
          :src="item.avatarUrl"
          alt=""
          class="profile-avatar"
        />
        <div v-else class="profile-avatar avatar-fallback">
          {{ getInitials(item.userName) }}
        </div>

        <div class="profile-row-main">
          <div class="name">@{{ item.userName }}</div>
          <div v-if="item.meta" class="meta">{{ item.meta }}</div>
        </div>
      </RouterLink>
    </div>
  </div>
</template>

<script setup>
import { useProfileRoute } from "@/features/userProfile/composables/useProfileRoute";
import { getInitials } from "@/features/userProfile/utils/subscriptionList";

defineProps({
  items: {
    type: Array,
    default: () => [],
  },
  loading: {
    type: Boolean,
    default: false,
  },
  emptyText: {
    type: String,
    default: "Список пуст",
  },
});

const { profileRoute } = useProfileRoute();
</script>

<style scoped>
.list-state {
  color: var(--text-secondary);
  padding: 8px 0;
}

.list-rows {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.profile-row {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.03);
  color: inherit;
  text-decoration: none;
  transition: background 0.2s ease;
}

.profile-row:hover {
  background: rgba(255, 255, 255, 0.07);
}

.profile-avatar {
  width: 40px;
  height: 40px;
  border-radius: 999px;
  object-fit: cover;
  flex: 0 0 auto;
}

.avatar-fallback {
  display: flex;
  align-items: center;
  justify-content: center;
  background: #666;
  color: white;
  font-size: 13px;
  font-weight: 700;
}

.profile-row-main {
  min-width: 0;
}

.name {
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.meta {
  font-size: 13px;
  color: var(--text-secondary);
  margin-top: 3px;
}
</style>
