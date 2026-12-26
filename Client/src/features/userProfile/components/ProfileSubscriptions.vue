<template>
  <div class="subscriptions">
    <div class="summary-cards">
      <button
        class="summary-card"
        :class="{ active: activeList === 'followers' }"
        type="button"
        @click="activeList = 'followers'"
      >
        <div class="summary-label">Подписчики</div>
        <div class="summary-value">{{ followersCount }}</div>
      </button>

      <button
        class="summary-card"
        :class="{ active: activeList === 'following' }"
        type="button"
        @click="activeList = 'following'"
      >
        <div class="summary-label">Подписки</div>
        <div class="summary-value">{{ followingCount }}</div>
      </button>
    </div>

    <section class="list-block">
      <h3>{{ activeList === "followers" ? "Подписчики" : "Подписки" }}</h3>
      <ProfileUserList
        :items="activeItems"
        :loading="subscriptionsLoading"
        :empty-text="activeList === 'followers' ? 'Пока нет подписчиков' : 'Пока нет подписок'"
      />
    </section>
  </div>
</template>

<script setup>
import { computed, ref } from "vue";
import ProfileUserList from "@/features/userProfile/components/ProfileUserList.vue";
import { mapFollowerItem, mapFollowingItem } from "@/features/userProfile/utils/subscriptionList";

const props = defineProps({
  subscriptionInfo: {
    type: Object,
    default: null,
  },
  followers: {
    type: Array,
    default: () => [],
  },
  following: {
    type: Array,
    default: () => [],
  },
  subscriptionsLoading: {
    type: Boolean,
    default: false,
  },
});

const activeList = ref("followers");

const followerItems = computed(() => props.followers.map(mapFollowerItem));
const followingItems = computed(() => props.following.map(mapFollowingItem));

const followersCount = computed(
  () => props.subscriptionInfo?.followersCount ?? followerItems.value.length
);
const followingCount = computed(
  () => props.subscriptionInfo?.followingCount ?? followingItems.value.length
);

const activeItems = computed(() =>
  activeList.value === "followers" ? followerItems.value : followingItems.value
);
</script>

<style scoped>
.summary-cards {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
  margin-bottom: 16px;
}

.summary-card {
  padding: 16px;
  border: 1px solid var(--border-color, #333);
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.03);
  color: inherit;
  text-align: left;
  cursor: pointer;
  font: inherit;
}

.summary-card.active {
  border-color: var(--btn-primary-bg);
  box-shadow: inset 0 0 0 1px var(--btn-primary-bg);
}

.summary-label {
  font-size: 13px;
  color: var(--text-secondary);
  margin-bottom: 8px;
}

.summary-value {
  font-size: 28px;
  font-weight: 700;
}

.list-block {
  border: 1px solid var(--border-color, #333);
  border-radius: 12px;
  padding: 16px;
}

.list-block h3 {
  margin: 0 0 12px;
  font-size: 16px;
}
</style>
