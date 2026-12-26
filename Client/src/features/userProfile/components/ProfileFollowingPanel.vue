<template>
  <section class="following-panel">
    <button
      class="following-toggle"
      type="button"
      :aria-expanded="open"
      @click="open = !open"
    >
      <span>Подписки</span>
      <span class="following-count">{{ following.length }}</span>
      <span class="following-chevron">{{ open ? "Скрыть" : "Показать" }}</span>
    </button>

    <div v-if="open" class="following-body">
      <ProfileUserList
        :items="items"
        :loading="loading"
        empty-text="Пока нет подписок"
      />
    </div>
  </section>
</template>

<script setup>
import { computed, ref } from "vue";
import ProfileUserList from "@/features/userProfile/components/ProfileUserList.vue";
import { mapFollowingItem } from "@/features/userProfile/utils/subscriptionList";

const props = defineProps({
  following: {
    type: Array,
    default: () => [],
  },
  loading: {
    type: Boolean,
    default: false,
  },
});

const open = ref(false);
const items = computed(() => props.following.map(mapFollowingItem));
</script>

<style scoped>
.following-panel {
  margin-top: 20px;
  border: 1px solid var(--border-color, #333);
  border-radius: 12px;
  overflow: hidden;
}

.following-toggle {
  width: 100%;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 14px 16px;
  border: 0;
  background: rgba(255, 255, 255, 0.03);
  color: inherit;
  font: inherit;
  cursor: pointer;
  text-align: left;
}

.following-count {
  min-width: 28px;
  padding: 2px 8px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.08);
  text-align: center;
  font-size: 13px;
}

.following-chevron {
  margin-left: auto;
  color: var(--text-secondary);
  font-size: 13px;
}

.following-body {
  padding: 12px 16px 16px;
}
</style>
